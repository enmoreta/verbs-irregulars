using System.Text.Json;
using Microsoft.JSInterop;

namespace VerbsIrregulars.Services;

// Qui juga en aquest navegador: un Id que no canvia mai i un sobrenom per a la classificació.
public class Usuari(IJSRuntime js)
{
    private const string Clau = "usuari";

    public Guid Id { get; private set; }
    public string? Sobrenom { get; private set; }
    public bool Identificat => Sobrenom is not null;

    private bool _carregat;

    public async Task CarregarAsync()
    {
        if (_carregat) return;
        var json = await js.InvokeAsync<string?>("localStorage.getItem", Clau);
        var dades = string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<Dades>(json);
        Id = dades?.Id ?? Guid.NewGuid();
        Sobrenom = dades?.Sobrenom;
        _carregat = true;
    }

    // Es manté l'Id: les puntuacions anteriors continuen sent d'aquest usuari.
    public async Task DesarSobrenomAsync(string sobrenom)
    {
        Sobrenom = sobrenom.Trim();
        await js.InvokeVoidAsync("localStorage.setItem", Clau, JsonSerializer.Serialize(new Dades { Id = Id, Sobrenom = Sobrenom }));
    }

    private class Dades
    {
        public Guid Id { get; set; }
        public string? Sobrenom { get; set; }
    }
}
