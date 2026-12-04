// Avanzado 15 · Punto de entrada de la API: dotnet run --project src/AutoShop.Api  → http://localhost:5080
// Toda la configuración está en ApiTaller para poder arrancar la misma aplicación desde la consola de lecciones
// y desde los tests (WebApplicationFactory<Program>).
await AutoShop.Api.ApiTaller.Crear(args).RunAsync();
