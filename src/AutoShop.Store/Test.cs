namespace AutoShop.Store;


public class Test 
{


    public Test(){

    }

    public void Revisar(Vehiculo vehiculo)
    {
        Console.WriteLine($"Revisando vehículo: {vehiculo.Marca} {vehiculo.Modelo}");
    }

    public void Revisar(Moto moto)
    {
        Console.WriteLine($"Revisando moto: {moto.Marca} {moto.Modelo}");
    }

    public void Revisar(string? texto)
    {
        Console.WriteLine($"Revisando texto: {texto}");
    }

    
    


}