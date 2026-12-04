using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace VerbsIrregulars.Services;

// Desa les dades d'aquest navegador a wwwroot/data del repositori amb un sol commit; el workflow ho desplega.
// El token de GitHub només es guarda al localStorage d'aquest navegador.
public class Publicador(HttpClient http, IJSRuntime js, JsonStore store)
{
    public const string Repositori = "enmoreta/verbs-irregulars";
    private const string Branca = "main";
    private const string ClauToken = "github-token";

    public async Task<bool> TeTokenAsync() => !string.IsNullOrEmpty(await Token());

    public Task DesarTokenAsync(string token) => js.InvokeVoidAsync("localStorage.setItem", ClauToken, token.Trim()).AsTask();

    public Task OblidarTokenAsync() => js.InvokeVoidAsync("localStorage.removeItem", ClauToken).AsTask();

    public async Task PublicarAsync()
    {
        var token = await Token() ?? throw new PublicacioException("Primer cal desar el token de GitHub.");
        var (versio, fitxers) = store.PrepararPublicacio();

        var referencia = await Api(token, HttpMethod.Get, $"git/ref/heads/{Branca}");
        var pare = referencia.GetProperty("object").GetProperty("sha").GetString()!;
        var commitPare = await Api(token, HttpMethod.Get, $"git/commits/{pare}");
        var arbreBase = commitPare.GetProperty("tree").GetProperty("sha").GetString()!;

        var arbre = await Api(token, HttpMethod.Post, "git/trees", new
        {
            base_tree = arbreBase,
            tree = fitxers.Select(f => new { path = f.Key, mode = "100644", type = "blob", content = f.Value })
        });
        var commit = await Api(token, HttpMethod.Post, "git/commits", new
        {
            message = "Dades publicades des de l'app",
            tree = arbre.GetProperty("sha").GetString(),
            parents = new[] { pare }
        });
        await Api(token, HttpMethod.Patch, $"git/refs/heads/{Branca}", new { sha = commit.GetProperty("sha").GetString() });

        await store.MarcarPublicatAsync(versio);
    }

    private async Task<string?> Token() => await js.InvokeAsync<string?>("localStorage.getItem", ClauToken);

    private async Task<JsonElement> Api(string token, HttpMethod metode, string ruta, object? cos = null)
    {
        var peticio = new HttpRequestMessage(metode, $"https://api.github.com/repos/{Repositori}/{ruta}");
        peticio.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        peticio.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        peticio.SetBrowserRequestCache(BrowserRequestCache.NoStore); // la referència de main ha de ser l'actual
        if (cos is not null) peticio.Content = JsonContent.Create(cos);

        HttpResponseMessage resposta;
        try { resposta = await http.SendAsync(peticio); }
        catch (HttpRequestException) { throw new PublicacioException("No hi ha connexió amb GitHub."); }

        if (resposta.IsSuccessStatusCode) return await resposta.Content.ReadFromJsonAsync<JsonElement>();
        throw new PublicacioException(resposta.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "GitHub no accepta el token: potser està mal copiat o ha caducat.",
            HttpStatusCode.Forbidden or HttpStatusCode.NotFound =>
                $"El token no té permís per escriure a {Repositori} (cal «Contents: Read and write»).",
            HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity =>
                "El repositori ha canviat mentre es publicava. Torna-ho a provar.",
            _ => $"GitHub ha respost amb un error ({(int)resposta.StatusCode})."
        });
    }
}

public class PublicacioException(string missatge) : Exception(missatge);
