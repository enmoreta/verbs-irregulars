using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.JSInterop;
using VerbsIrregulars.Models;

namespace VerbsIrregulars.Services;

// Guarda verbs i exàmens al localStorage del navegador; els de wwwroot/data s'hi afegeixen la primera vegada que es veuen.
public class JsonStore(HttpClient http, IJSRuntime js)
{
    private const string ClauVerbs = "verbs";
    private const string ClauExamens = "examens";
    private const string ClauVistos = "inclosos-vistos";

    private List<Verb> _verbs = [];
    private List<Examen> _examens = [];
    private Task? _carrega;

    public Task CarregarAsync() => _carrega ??= Carregar();

    public List<Verb> GetVerbs() => _verbs.ToList();

    public List<Examen> GetExamens() => _examens.OrderBy(e => e.Numero).ToList();

    public async Task GuardarVerbAsync(Verb verb)
    {
        var i = _verbs.FindIndex(v => v.Id == verb.Id);
        if (i >= 0) _verbs[i] = verb; else _verbs.Add(verb);
        await Desar(ClauVerbs, _verbs);
    }

    public async Task EsborrarVerbAsync(Guid id)
    {
        _verbs.RemoveAll(v => v.Id == id);
        await Desar(ClauVerbs, _verbs);
    }

    public async Task GuardarExamenAsync(Examen examen)
    {
        var i = _examens.FindIndex(e => e.Numero == examen.Numero);
        if (i >= 0) _examens[i] = examen; else _examens.Add(examen);
        await Desar(ClauExamens, _examens);
    }

    // Retorna false si l'examen encara té verbs.
    public async Task<bool> EsborrarExamenAsync(int numero)
    {
        if (_verbs.Any(v => v.Examen == numero)) return false;
        _examens.RemoveAll(e => e.Numero == numero);
        await Desar(ClauExamens, _examens);
        return true;
    }

    public string Exportar() =>
        JsonSerializer.Serialize(new Copia { Examens = GetExamens(), Verbs = _verbs }, new JsonSerializerOptions { WriteIndented = true });

    // Substitueix totes les dades per les del fitxer.
    public async Task ImportarAsync(string json)
    {
        var copia = JsonSerializer.Deserialize<Copia>(json) ?? throw new InvalidDataException("Fitxer buit");
        _examens = copia.Examens;
        _verbs = copia.Verbs;
        await Desar(ClauExamens, _examens);
        await Desar(ClauVerbs, _verbs);
    }

    private async Task Carregar()
    {
        _verbs = await Llegir<Verb>(ClauVerbs);
        _examens = await Llegir<Examen>(ClauExamens);
        var vistos = (await Llegir<string>(ClauVistos)).ToHashSet();

        var examensInclosos = await http.GetFromJsonAsync<List<Examen>>("data/examens.json") ?? [];
        var verbsInclosos = await http.GetFromJsonAsync<List<Verb>>("data/verbs.json") ?? [];

        // Els inclosos manen: s'afegeixen o s'actualitzen, excepte els que s'han esborrat aquí.
        foreach (var e in examensInclosos)
        {
            var nou = vistos.Add($"E{e.Numero}");
            var i = _examens.FindIndex(x => x.Numero == e.Numero);
            if (i >= 0) _examens[i] = e; else if (nou) _examens.Add(e);
        }
        foreach (var v in verbsInclosos)
        {
            var nou = vistos.Add($"V{v.Id}");
            var i = _verbs.FindIndex(x => x.Id == v.Id);
            if (i >= 0) _verbs[i] = v; else if (nou) _verbs.Add(v);
        }

        await Desar(ClauExamens, _examens);
        await Desar(ClauVerbs, _verbs);
        await Desar(ClauVistos, vistos.ToList());
    }

    private async Task<List<T>> Llegir<T>(string clau)
    {
        var json = await js.InvokeAsync<string?>("localStorage.getItem", clau);
        return string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<T>>(json) ?? [];
    }

    private async Task Desar<T>(string clau, List<T> dades) =>
        await js.InvokeVoidAsync("localStorage.setItem", clau, JsonSerializer.Serialize(dades));

    private class Copia
    {
        public List<Examen> Examens { get; set; } = [];
        public List<Verb> Verbs { get; set; } = [];
    }
}
