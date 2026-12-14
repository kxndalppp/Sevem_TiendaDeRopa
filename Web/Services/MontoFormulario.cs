using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace Web.Services;

// El navegador envía input[type=number] con punto incluso en equipos con coma decimal.
public sealed class MontoFormulario : IModelBinderProvider, IModelBinder
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.UnderlyingOrModelType == typeof(decimal)
        && context.BindingInfo.BindingSource?.CanAcceptDataFrom(BindingSource.Body) != true ? this : null;

    public Task BindModelAsync(ModelBindingContext context)
    {
        if (!context.HttpContext.Request.HasFormContentType)
            return new SimpleTypeModelBinder(context.ModelType,
                context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()).BindModelAsync(context);
        var valor = context.ValueProvider.GetValue(context.ModelName);
        if (valor == ValueProviderResult.None) return Task.CompletedTask;
        context.ModelState.SetModelValue(context.ModelName,valor);
        var texto = valor.FirstValue?.Trim() ?? "";
        if (texto.Length == 0 && context.ModelMetadata.IsReferenceOrNullableType)
            context.Result = ModelBindingResult.Success(null);
        else if (valor.Length == 1 && Regex.IsMatch(texto,@"^-?[0-9]{1,16}([.,][0-9]{1,2})?$")
            && decimal.TryParse(texto.Replace(',','.'),NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,out var numero))
            context.Result = ModelBindingResult.Success(numero);
        else
            context.ModelState.TryAddModelError(context.ModelName,"Ingresá el importe sin separadores de miles y con hasta dos decimales.");
        return Task.CompletedTask;
    }
}
