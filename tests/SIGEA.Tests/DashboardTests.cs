using SIGEA.Business.Servicios;

namespace SIGEA.Tests;

/// <summary>Pruebas de la clasificación por rango de edad usada en el dashboard y en el reporte de estadísticas.</summary>
public class DashboardTests
{
    private static readonly DateTime Hoy = new(2026, 11, 29);

    [Theory]
    [InlineData("2010-06-01", "Menos de 18")]
    [InlineData("2008-11-29", "18 a 24")]   // cumple 18 exactamente hoy
    [InlineData("2008-11-30", "Menos de 18")] // cumple 18 mañana
    [InlineData("2002-01-15", "18 a 24")]
    [InlineData("1995-03-10", "25 a 34")]
    [InlineData("1985-12-31", "35 a 44")]
    [InlineData("1970-07-07", "45 a 59")]
    [InlineData("1950-02-02", "60 o más")]
    public void RangoEdad_clasifica_por_edad_cumplida(string nacimiento, string esperado) =>
        Assert.Equal(esperado, DashboardService.RangoEdad(DateTime.Parse(nacimiento), Hoy));

    [Fact]
    public void RangoEdad_sin_fecha_o_fecha_futura_es_sin_dato()
    {
        Assert.Equal("Sin dato", DashboardService.RangoEdad(null, Hoy));
        Assert.Equal("Sin dato", DashboardService.RangoEdad(Hoy.AddDays(1), Hoy));
    }

    [Fact]
    public void Todos_los_rangos_devueltos_existen_en_la_serie_del_grafico()
    {
        for (var anios = 0; anios <= 100; anios++)
            Assert.Contains(DashboardService.RangoEdad(Hoy.AddYears(-anios), Hoy), DashboardService.RangosEdad);
    }
}
