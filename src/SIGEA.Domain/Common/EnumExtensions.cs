using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SIGEA.Domain.Common;

public static class EnumExtensions
{
    /// <summary>Nombre legible de un valor de enumeración (atributo [Display]) — "EnCurso" → "En curso".</summary>
    public static string Nombre(this Enum valor) =>
        valor.GetType().GetField(valor.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? valor.ToString();
}
