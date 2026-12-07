using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CarWash.Presentacion.Operacion
{
    public static class WhatsAppManualTemplateRenderer
    {
        private static readonly Regex Marker = new Regex(@"\{([^{}]+)\}", RegexOptions.Compiled);

        public static string Render(string template, IReadOnlyDictionary<string, string?> values)
        {
            if (string.IsNullOrWhiteSpace(template))
                throw new InvalidOperationException("La plantilla de WhatsApp esta vacia.");
            if (values == null)
                throw new ArgumentNullException(nameof(values));

            var rendered = Marker.Replace(template, match =>
            {
                var name = match.Groups[1].Value;
                if (!values.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
                    throw new InvalidOperationException("La plantilla contiene un marcador sin valor.");
                return value;
            });

            if (rendered.IndexOf('{') >= 0 || rendered.IndexOf('}') >= 0)
                throw new InvalidOperationException("La plantilla contiene un marcador incompleto.");
            return rendered;
        }
    }
}
