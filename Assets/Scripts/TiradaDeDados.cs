using System;

public class TiradaDeDados
{
    private static Random random = new Random();

    public static int TirarDados(int cantidadDados, int carasPorDado)
    {
        if (cantidadDados <= 0 || carasPorDado <= 0)
        {
            throw new ArgumentException("La cantidad de dados y caras por dado deben ser mayores que cero.");
        }

        int resultado = 0;

        for (int i = 0; i < cantidadDados; i++)
        {
            resultado += random.Next(1, carasPorDado + 1);
        }

       
        return resultado;
    }

    // El dado original se consume exactamente como antes si no hay uno solo de los
    // estados de Suerte. Cada intento repite el grupo entero sin bonus ni efectos.
    public static int TirarDanio(Unidad autor, int cantidadDados, int carasPorDado)
    {
        int primario = TirarDados(cantidadDados, carasPorDado);
        var modo = SuerteCombate.Modo(autor);
        return modo == ModoSuerteCombate.Normal ? primario
            : SuerteCombate.Elegir(primario, TirarDados(cantidadDados, carasPorDado), modo);
    }

    public static void Main()
    {
        // Ejemplo de uso
        int resultadoTirada = TirarDados(3, 6);
        Console.WriteLine($"Resultado de la tirada: {resultadoTirada}");
    }
}