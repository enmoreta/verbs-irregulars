using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace VerbsIrregulars.Services;

// Puntuacions compartides a Supabase (taula de supabase/puntuacions.sql).
// La clau és la «publishable/anon», pública per disseny: les regles de la taula només deixen llegir i afegir.
public class Classificacio(HttpClient http, IJSRuntime js)
{
    public const string Url = "https://ugljhsmsdzxkgzecdurn.supabase.co";
    private const string Clau = "sb_publishable_WhZMB_yOR9WtcOtv5QQTFw_6311zHi_"; // publishable: pública per disseny
    private const string ClauPendents = "puntuacions-pendents";
    public const int LlargadaSobrenom = 20;

    public static bool Configurada => Url != "" && Clau != "";

    // Desa la puntuació; si no hi ha connexió, la guarda per enviar-la més tard. Retorna si s'ha pogut enviar tot.
    public async Task<bool> DesarAsync(Puntuacio p)
    {
        var pendents = await Pendents();
        pendents.Add(p);
        return await EnviarPendents(pendents);
    }

    public async Task<bool> EnviarPendentsAsync() => await EnviarPendents(await Pendents());

    public async Task<List<Puntuacio>> GetAsync(string activitatId, int examen)
    {
        var p = Peticio(HttpMethod.Get,
            $"puntuacions?select=usuari_id,sobrenom,activitat_id,examen,punts,maxim,creat&activitat_id=eq.{Uri.EscapeDataString(activitatId)}&examen=eq.{examen}");
        var r = await http.SendAsync(p);
        r.EnsureSuccessStatusCode();
        return await r.Content.ReadFromJsonAsync<List<Puntuacio>>() ?? [];
    }

    // Un altre usuari ja fa servir aquest sobrenom?
    public async Task<bool> SobrenomOcupatAsync(string sobrenom, Guid usuariId)
    {
        var p = Peticio(HttpMethod.Get,
            $"puntuacions?select=usuari_id&sobrenom=ilike.{Uri.EscapeDataString(Escapar(sobrenom.Trim()))}&usuari_id=neq.{usuariId}&limit=1");
        var r = await http.SendAsync(p);
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<List<JsonElement>>() ?? []).Count > 0;
    }

    private async Task<bool> EnviarPendents(List<Puntuacio> pendents)
    {
        if (pendents.Count > 0 && Configurada)
        {
            try
            {
                var p = Peticio(HttpMethod.Post, "puntuacions");
                p.Headers.Add("Prefer", "return=minimal");
                p.Content = JsonContent.Create(pendents);
                var r = await http.SendAsync(p);
                // Si la base de dades la rebutja (fora de límits), no té sentit tornar-ho a provar.
                if (r.IsSuccessStatusCode || (int)r.StatusCode is 400 or 409 or 422) pendents.Clear();
            }
            catch (HttpRequestException) { } // sense connexió: ja s'enviarà
        }
        await js.InvokeVoidAsync("localStorage.setItem", ClauPendents, JsonSerializer.Serialize(pendents));
        return pendents.Count == 0;
    }

    private async Task<List<Puntuacio>> Pendents()
    {
        var json = await js.InvokeAsync<string?>("localStorage.getItem", ClauPendents);
        return string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<Puntuacio>>(json) ?? [];
    }

    private static HttpRequestMessage Peticio(HttpMethod metode, string ruta)
    {
        var p = new HttpRequestMessage(metode, $"{Url}/rest/v1/{ruta}");
        p.Headers.Add("apikey", Clau);
        p.SetBrowserRequestCache(BrowserRequestCache.NoStore);
        return p;
    }

    // ilike fa servir % i _ com a comodins.
    private static string Escapar(string text) => text.Replace("\\", "\\\\").Replace("%", @"\%").Replace("_", @"\_");
}

public class Puntuacio
{
    [JsonPropertyName("usuari_id")] public Guid UsuariId { get; set; }
    [JsonPropertyName("sobrenom")] public string Sobrenom { get; set; } = "";
    [JsonPropertyName("activitat_id")] public string ActivitatId { get; set; } = "";
    [JsonPropertyName("examen")] public int Examen { get; set; }
    [JsonPropertyName("punts")] public int Punts { get; set; }
    [JsonPropertyName("maxim")] public int Maxim { get; set; }
    [JsonPropertyName("creat"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DateTimeOffset? Creat { get; set; }
}
