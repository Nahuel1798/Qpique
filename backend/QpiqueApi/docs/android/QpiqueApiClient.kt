@file:Suppress("unused")

package com.tuempresa.qpique.network

import com.google.gson.GsonBuilder
import okhttp3.Interceptor
import okhttp3.MultipartBody
import okhttp3.OkHttpClient
import okhttp3.RequestBody
import okhttp3.RequestBody.Companion.asRequestBody
import okhttp3.RequestBody.Companion.toRequestBody
import okhttp3.logging.HttpLoggingInterceptor
import retrofit2.HttpException
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory
import retrofit2.http.Body
import retrofit2.http.DELETE
import retrofit2.http.GET
import retrofit2.http.Multipart
import retrofit2.http.POST
import retrofit2.http.PUT
import retrofit2.http.Part
import retrofit2.http.Path
import retrofit2.http.Query
import java.io.File

/**
 * Cliente Retrofit de ejemplo para la API de Qpique.
 * Los nombres de propiedades coinciden con el JSON camelCase del backend (DTOs/ApiDtos.cs).
 */
object QpiqueApi {

    fun create(baseUrl: String, tokenProvider: () -> String?): QpiqueApiService {
        val authInterceptor = Interceptor { chain ->
            val token = tokenProvider()
            val request = if (token.isNullOrBlank()) {
                chain.request()
            } else {
                chain.request().newBuilder()
                    .header("Authorization", "Bearer $token")
                    .build()
            }
            chain.proceed(request)
        }

        val logging = HttpLoggingInterceptor().apply {
            level = HttpLoggingInterceptor.Level.BODY // desactivar en release
        }

        val client = OkHttpClient.Builder()
            .addInterceptor(authInterceptor)
            .addInterceptor(logging)
            .build()

        val gson = GsonBuilder()
            .setDateFormat("yyyy-MM-dd'T'HH:mm:ss.SSS'Z'")
            .create()

        return Retrofit.Builder()
            .baseUrl(if (baseUrl.endsWith("/")) baseUrl else "$baseUrl/")
            .client(client)
            .addConverterFactory(GsonConverterFactory.create(gson))
            .build()
            .create(QpiqueApiService::class.java)
    }

    /** Las imágenes del backend son rutas relativas: prefijar con la URL base. */
    fun assetUrl(baseUrl: String, path: String?): String = when {
        path.isNullOrBlank() -> "http://10.0.2.2:5210/img/avatar.png"
        path.startsWith("http://", true) || path.startsWith("https://", true) -> path
        else -> baseUrl.trimEnd('/') + "/" + path.trimStart('/')
    }

    fun HttpException.mensaje(): String = try {
        val error = errorBody()?.charStream()?.use {
            GsonBuilder().create().fromJson(it, ErrorResponse::class.java)
        }
        error?.message?.takeIf { it.isNotBlank() } ?: "Error ${code()}"
    } catch (_: Exception) {
        "Error ${code()}"
    }

    fun texto(value: String): RequestBody = value.toRequestBody(MultipartBody.FORM)

    fun archivo(parte: String, file: File): MultipartBody.Part =
        MultipartBody.Part.createFormData(parte, file.name, file.asRequestBody())
}

interface QpiqueApiService {

    // ---------------- Auth (público) ----------------

    @POST("api/auth/login")
    suspend fun login(@Body body: LoginRequest): AuthResponse

    @POST("api/auth/register")
    suspend fun register(@Body body: RegisterRequest): AuthResponse

    // ---------------- Auth (Bearer) ----------------

    @GET("api/auth/me")
    suspend fun me(): UsuarioResponse

    @Multipart
    @PUT("api/auth/profile")
    suspend fun actualizarPerfil(
        @Part("nombre") nombre: RequestBody,
        @Part("apellido") apellido: RequestBody,
        @Part("phoneNumber") telefono: RequestBody? = null,
        @Part avatar: MultipartBody.Part? = null
    ): UsuarioResponse

    @POST("api/auth/change-password")
    suspend fun cambiarPassword(@Body body: ChangePasswordRequest): MensajeResponse

    // ---------------- Productos y categorías ----------------

    @GET("api/ProductosApi/Filtrados")
    suspend fun productosFiltrados(
        @Query("categoriaId") categoriaId: Int? = null,
        @Query("nombre") nombre: String? = null,
        @Query("page") pagina: Int = 1,
        @Query("pageSize") tamanoPagina: Int = 6
    ): ProductoPaginadoResponse

    @GET("api/ProductosApi/Categorias")
    suspend fun categorias(): List<CategoriaResponse>

    @GET("api/ProductosApi/Ids")
    suspend fun productosPorIds(@Query("ids") ids: String): List<ProductoResponse>

    @GET("api/ProductosApi/{id}")
    suspend fun producto(@Path("id") id: Int): ProductoResponse

    @Multipart
    @POST("api/ProductosApi")
    suspend fun crearProducto(
        @Part("Nombre") nombre: RequestBody,
        @Part("Descripcion") descripcion: RequestBody? = null,
        @Part("Precio") precio: RequestBody,
        @Part("Stock") stock: RequestBody,
        @Part("CategoriaId") categoriaId: RequestBody,
        @Part imagen: MultipartBody.Part? = null
    ): ProductoCreadoResponse

    @Multipart
    @PUT("api/ProductosApi/{id}")
    suspend fun actualizarProducto(
        @Path("id") id: Int,
        @Part("Id") productoId: RequestBody,
        @Part("Nombre") nombre: RequestBody,
        @Part("Descripcion") descripcion: RequestBody? = null,
        @Part("Precio") precio: RequestBody,
        @Part("Stock") stock: RequestBody,
        @Part("CategoriaId") categoriaId: RequestBody,
        @Part nuevaImagen: MultipartBody.Part? = null
    )

    @DELETE("api/ProductosApi/{id}")
    suspend fun borrarProducto(@Path("id") id: Int)

    @GET("api/CategoriasApi")
    suspend fun categoriasAdmin(): List<CategoriaResponse>

    @GET("api/CategoriasApi/{id}")
    suspend fun categoria(@Path("id") id: Int): CategoriaResponse

    @Multipart
    @POST("api/CategoriasApi")
    suspend fun crearCategoria(
        @Part("Nombre") nombre: RequestBody,
        @Part imagen: MultipartBody.Part? = null
    ): CategoriaResponse

    @Multipart
    @PUT("api/CategoriasApi/{id}")
    suspend fun actualizarCategoria(
        @Path("id") id: Int,
        @Part("Id") categoriaId: RequestBody,
        @Part("Nombre") nombre: RequestBody,
        @Part imagen: MultipartBody.Part? = null
    ): CategoriaResponse

    @DELETE("api/CategoriasApi/{id}")
    suspend fun borrarCategoria(@Path("id") id: Int)

    // ---------------- Clientes ----------------

    @GET("api/ClientesApi")
    suspend fun clientes(): List<ClienteResponse>

    @GET("api/ClientesApi/Paginado")
    suspend fun clientesPaginados(
        @Query("page") pagina: Int = 1,
        @Query("pageSize") tamanoPagina: Int = 10,
        @Query("search") busqueda: String = ""
    ): ClientePaginadoResponse

    @GET("api/ClientesApi/Buscar")
    suspend fun buscarClientes(@Query("nombre") nombre: String): List<ClienteResponse>

    @GET("api/ClientesApi/{id}")
    suspend fun cliente(@Path("id") id: Int): ClienteResponse

    @POST("api/ClientesApi")
    suspend fun crearCliente(@Body body: ClienteRequest): ClienteCreadoResponse

    @PUT("api/ClientesApi/{id}")
    suspend fun actualizarCliente(@Path("id") id: Int, @Body body: ClienteRequest): MensajeResponse

    @DELETE("api/ClientesApi/{id}")
    suspend fun borrarCliente(@Path("id") id: Int): MensajeResponse

    // ---------------- Ventas ----------------

    @GET("api/VentasApi/Filtradas")
    suspend fun ventasFiltradas(
        @Query("cliente") cliente: String? = null,
        @Query("producto") producto: String? = null,
        @Query("dia") dia: String? = null,
        @Query("fechaDesde") fechaDesde: String? = null,
        @Query("fechaHasta") fechaHasta: String? = null,
        @Query("page") pagina: Int = 1,
        @Query("pageSize") tamanoPagina: Int = 6
    ): VentaPaginadaResponse

    @GET("api/VentasApi/Resumen")
    suspend fun resumenGanancias(): ResumenGananciasResponse

    @POST("api/VentasApi")
    suspend fun crearVenta(@Body body: VentaCrearRequest): VentaCreadaResponse

    @PUT("api/VentasApi/{id}")
    suspend fun actualizarVenta(@Path("id") id: Int, @Body body: VentaActualizarRequest): VentaActualizadaResponse

    @DELETE("api/VentasApi/{id}")
    suspend fun borrarVenta(@Path("id") id: Int)

    // ---------------- Usuarios / roles ----------------

    @GET("api/RolesApi/roles")
    suspend fun rolesDisponibles(): List<String>

    @GET("api/RolesApi")
    suspend fun usuarios(@Query("searchString") busqueda: String? = null): List<UsuarioResponse>

    @GET("api/RolesApi/Usuarios")
    suspend fun usuariosPaginados(
        @Query("searchString") busqueda: String? = null,
        @Query("page") pagina: Int = 1,
        @Query("pageSize") tamanoPagina: Int = 10
    ): UsuarioPaginadoResponse

    @GET("api/RolesApi/{id}")
    suspend fun usuario(@Path("id") id: String): UsuarioResponse

    @PUT("api/RolesApi/{id}")
    suspend fun actualizarUsuario(@Path("id") id: String, @Body body: UsuarioUpdateRequest)

    @DELETE("api/RolesApi/{id}")
    suspend fun borrarUsuario(@Path("id") id: String)

    @Multipart
    @POST("api/RolesApi/{id}/avatar")
    suspend fun cambiarAvatar(@Path("id") id: String, @Part file: MultipartBody.Part): AvatarResponse

    @GET("api/UserInfo/roles")
    suspend fun misRoles(): List<String>

    @GET("health")
    suspend fun health(): HealthResponse
}

// ---------------- Modelos (espejo de DTOs/ApiDtos.cs) ----------------

data class HealthResponse(val status: String)
data class ErrorResponse(val message: String)
data class MensajeResponse(val message: String)
data class AvatarResponse(val message: String, val avatarUrl: String?)

data class LoginRequest(val email: String, val password: String)
data class RegisterRequest(val nombre: String, val apellido: String, val email: String, val password: String)
data class ChangePasswordRequest(val currentPassword: String, val newPassword: String)

data class AuthResponse(val token: String, val expiration: String, val user: UsuarioResponse)

data class UsuarioResponse(
    val id: String,
    val nombre: String?,
    val apellido: String?,
    val email: String,
    val userName: String,
    val phoneNumber: String?,
    val avatar: String?,
    val roles: List<String>
)

data class UsuarioPaginadoResponse(val total: Int, val usuarios: List<UsuarioResponse>)
data class UsuarioUpdateRequest(
    val id: String,
    val nombre: String?,
    val apellido: String?,
    val email: String,
    val nuevoRol: String
)

data class ProductoResponse(
    val id: Int,
    val nombre: String,
    val descripcion: String?,
    val imagenUrl: String?,
    val precio: java.math.BigDecimal,
    val stock: Int,
    val estado: Boolean,
    val categoriaNombre: String?,
    val categoriaId: Int
)

data class ProductoPaginadoResponse(val total: Int, val productos: List<ProductoResponse>)
data class ProductoCreadoResponse(val id: Int, val nombre: String)
data class CategoriaResponse(
    val id: Int,
    val nombre: String,
    val imagenUrl: String?,
    val estado: Boolean
)

data class ClienteResponse(
    val id: Int,
    val nombre: String,
    val apellido: String,
    val telefono: String?,
    val email: String?
)

data class ClienteRequest(
    val id: Int = 0,
    val nombre: String,
    val apellido: String,
    val telefono: String? = null,
    val email: String? = null
)

data class ClienteCreadoResponse(val id: Int, val nombre: String, val apellido: String, val email: String?)
data class ClientePaginadoResponse(val total: Int, val clientes: List<ClienteResponse>)

data class DetalleVentaResponse(
    val productoId: Int,
    val productoNombre: String,
    val cantidad: Int,
    val precioUnitario: java.math.BigDecimal,
    val imagenUrl: String?
)

data class VentaResumenResponse(
    val id: Int,
    val fecha: String,
    val clienteNombre: String,
    val total: java.math.BigDecimal,
    val detalles: List<DetalleVentaResponse>
)

data class VentaPaginadaResponse(val total: Int, val ventas: List<VentaResumenResponse>)
data class ResumenGananciasResponse(
    val totalHoy: java.math.BigDecimal,
    val totalSemana: java.math.BigDecimal,
    val totalMes: java.math.BigDecimal
)

data class DetalleCrearRequest(val productoId: Int, val cantidad: Int)
data class VentaCrearRequest(val clienteId: Int, val detalles: List<DetalleCrearRequest>)
data class VentaCreadaResponse(val id: Int, val total: java.math.BigDecimal)

data class DetalleActualizarRequest(val productoId: Int, val cantidad: Int, val precioUnitario: java.math.BigDecimal)
data class VentaActualizarRequest(val detalles: List<DetalleActualizarRequest>)
data class VentaActualizadaResponse(val total: java.math.BigDecimal)
