using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.JSInterop;
using VerbsIrregulars.Models;

namespace VerbsIrregulars.Services;

// Guarda les dades al localStorage del navegador. Les de wwwroot/data manen: quan se'n publica una versió nova,
// substitueixen les d'aquest navegador.
public class JsonStore(HttpClient http, IJSRuntime js)
{
    private const string ClauMateries = "materies";
    private const string ClauActivitats = "activitats";
    private const string ClauExamens = "examens-activitat";
    private const string ClauFitxes = "fitxes";
    private const string ClauVistos = "inclosos-vistos";
    private const string ClauVersio = "versio-dades";
    private const string ClauPublicat = "dades-publicades";

    private List<Materia> _materies = [];
    private List<Activitat> _activitats = [];
    private List<Examen> _examens = [];
    private List<Fitxa> _fitxes = [];
    private Task? _carrega;
    private string? _publicat; // les dades tal com són al repositori (o com s'hi acaben de publicar)

    public Task CarregarAsync() => _carrega ??= Carregar();

    // ---- Consultes ----

    public List<Materia> GetMateries() => _materies.OrderBy(m => m.Nom).ToList();

    public List<Activitat> GetActivitats(string? materiaId = null) =>
        _activitats.Where(a => materiaId is null || a.MateriaId == materiaId).OrderBy(a => a.Nom).ToList();

    public Activitat? GetActivitat(string id) => _activitats.FirstOrDefault(a => a.Id == id);

    public Materia? GetMateria(string id) => _materies.FirstOrDefault(m => m.Id == id);

    public List<Examen> GetExamens(string activitatId) =>
        _examens.Where(e => e.ActivitatId == activitatId).OrderBy(e => e.Numero).ToList();

    public List<Fitxa> GetFitxes(string activitatId) => _fitxes.Where(f => f.ActivitatId == activitatId).ToList();

    // ---- Matèries ----

    public async Task GuardarMateriaAsync(Materia materia)
    {
        Substituir(_materies, materia, m => m.Id == materia.Id);
        await Desar(ClauMateries, _materies);
    }

    // Retorna false si encara té activitats.
    public async Task<bool> EsborrarMateriaAsync(string id)
    {
        if (_activitats.Any(a => a.MateriaId == id)) return false;
        _materies.RemoveAll(m => m.Id == id);
        await Desar(ClauMateries, _materies);
        return true;
    }

    // ---- Activitats ----

    // columnesEsborrades: posicions de les columnes tretes, per treure-les també de les fitxes.
    public async Task GuardarActivitatAsync(Activitat activitat, IEnumerable<int>? columnesEsborrades = null)
    {
        Substituir(_activitats, activitat, a => a.Id == activitat.Id);
        await Desar(ClauActivitats, _activitats);

        var esborrades = columnesEsborrades?.OrderDescending().ToList() ?? [];
        if (esborrades.Count == 0) return;
        foreach (var f in _fitxes.Where(f => f.ActivitatId == activitat.Id))
            foreach (var i in esborrades.Where(i => i < f.Valors.Count))
                f.Valors.RemoveAt(i);
        await Desar(ClauFitxes, _fitxes);
    }

    // Retorna false si encara té fitxes.
    public async Task<bool> EsborrarActivitatAsync(string id)
    {
        if (_fitxes.Any(f => f.ActivitatId == id)) return false;
        _activitats.RemoveAll(a => a.Id == id);
        _examens.RemoveAll(e => e.ActivitatId == id);
        await Desar(ClauActivitats, _activitats);
        await Desar(ClauExamens, _examens);
        return true;
    }

    // ---- Exàmens ----

    public async Task GuardarExamenAsync(Examen examen)
    {
        Substituir(_examens, examen, e => e.ActivitatId == examen.ActivitatId && e.Numero == examen.Numero);
        await Desar(ClauExamens, _examens);
    }

    // Retorna false si l'examen encara té fitxes.
    public async Task<bool> EsborrarExamenAsync(string activitatId, int numero)
    {
        if (_fitxes.Any(f => f.ActivitatId == activitatId && f.Examen == numero)) return false;
        _examens.RemoveAll(e => e.ActivitatId == activitatId && e.Numero == numero);
        await Desar(ClauExamens, _examens);
        return true;
    }

    // ---- Fitxes ----

    public async Task GuardarFitxaAsync(Fitxa fitxa)
    {
        Substituir(_fitxes, fitxa, f => f.Id == fitxa.Id);
        await Desar(ClauFitxes, _fitxes);
    }

    public async Task EsborrarFitxaAsync(Guid id)
    {
        _fitxes.RemoveAll(f => f.Id == id);
        await Desar(ClauFitxes, _fitxes);
    }

    // ---- Còpia ----

    public string Exportar() => JsonSerializer.Serialize(
        new Copia { Materies = _materies, Activitats = _activitats, Examens = _examens, Fitxes = _fitxes },
        new JsonSerializerOptions { WriteIndented = true });

    // Substitueix totes les dades per les del fitxer.
    public async Task ImportarAsync(string json)
    {
        var copia = JsonSerializer.Deserialize<Copia>(json) ?? throw new InvalidDataException("Fitxer buit");
        if (copia.Activitats.Count == 0) throw new InvalidDataException("El fitxer no té cap activitat");
        (_materies, _activitats, _examens, _fitxes) = (copia.Materies, copia.Activitats, copia.Examens, copia.Fitxes);
        await DesarTot();
    }

    // ---- Publicació (wwwroot/data) ----

    public bool HiHaCanvisSensePublicar => _publicat is not null && Canonic(Actual()) != _publicat;

    // Fitxers de wwwroot/data amb les dades d'aquest navegador i una versió nova.
    public (long Versio, Dictionary<string, string> Fitxers) PrepararPublicacio()
    {
        var c = Actual();
        var versio = long.Parse(DateTime.UtcNow.ToString("yyyyMMddHHmmss"));
        return (versio, new Dictionary<string, string>
        {
            ["wwwroot/data/materies.json"] = Fitxer(c.Materies),
            ["wwwroot/data/activitats.json"] = Fitxer(c.Activitats),
            ["wwwroot/data/examens.json"] = Fitxer(c.Examens),
            ["wwwroot/data/fitxes.json"] = Fitxer(c.Fitxes),
            ["wwwroot/data/versio.json"] = JsonSerializer.Serialize(new VersioDades { Versio = versio }, OpcionsFitxer) + "\n"
        });
    }

    // Quan es desplegui aquesta versió, aquest navegador ja la té i no cal substituir res.
    public async Task MarcarPublicatAsync(long versio)
    {
        _publicat = Canonic(Actual());
        await js.InvokeVoidAsync("localStorage.setItem", ClauVersio, versio.ToString());
        await js.InvokeVoidAsync("localStorage.setItem", ClauPublicat, _publicat);
    }

    private static readonly JsonSerializerOptions OpcionsFitxer = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // Un element per línia, perquè els canvis es llegeixin bé al git.
    private static string Fitxer<T>(List<T> llista) =>
        "[\n" + string.Join(",\n", llista.Select(x => "  " + JsonSerializer.Serialize(x, OpcionsFitxer))) + "\n]\n";

    private Copia Actual() => Ordenar(new Copia { Materies = _materies, Activitats = _activitats, Examens = _examens, Fitxes = _fitxes });

    private static Copia Ordenar(Copia c) => new()
    {
        Materies = c.Materies.OrderBy(m => m.Id, StringComparer.Ordinal).ToList(),
        Activitats = c.Activitats.OrderBy(a => a.Id, StringComparer.Ordinal).ToList(),
        Examens = c.Examens.OrderBy(e => e.ActivitatId, StringComparer.Ordinal).ThenBy(e => e.Numero).ToList(),
        Fitxes = c.Fitxes.OrderBy(f => f.ActivitatId, StringComparer.Ordinal).ThenBy(f => f.Examen)
            .ThenBy(f => f.Valor(0), StringComparer.OrdinalIgnoreCase).ThenBy(f => f.Id).ToList()
    };

    private static string Canonic(Copia c) => JsonSerializer.Serialize(Ordenar(c));

    // ---- Càrrega ----

    private async Task Carregar()
    {
        _materies = await Llegir<Materia>(ClauMateries);
        _activitats = await Llegir<Activitat>(ClauActivitats);
        _examens = await Llegir<Examen>(ClauExamens);
        _fitxes = await Llegir<Fitxa>(ClauFitxes);
        var vistos = (await Llegir<string>(ClauVistos)).ToHashSet();

        await MigrarVersioVerbs(vistos);

        var inclosos = new Copia
        {
            Materies = await Inclosos<Materia>("materies"),
            Activitats = await Inclosos<Activitat>("activitats"),
            Examens = await Inclosos<Examen>("examens"),
            Fitxes = await Inclosos<Fitxa>("fitxes")
        };
        var versioInclosa = (await http.GetFromJsonAsync<VersioDades>("data/versio.json"))?.Versio ?? 0;
        var versioLocal = long.TryParse(await js.InvokeAsync<string?>("localStorage.getItem", ClauVersio), out var v) ? v : (long?)null;

        if (versioLocal is null)
        {
            // Primera arrencada amb publicació: es barreja com abans per no perdre res del que hi hagi aquí.
            Sincronitzar(_materies, inclosos.Materies, m => $"M{m.Id}", vistos);
            Sincronitzar(_activitats, inclosos.Activitats, a => $"A{a.Id}", vistos);
            Sincronitzar(_examens, inclosos.Examens, e => $"E{e.ActivitatId}:{e.Numero}", vistos);
            Sincronitzar(_fitxes, inclosos.Fitxes, f => $"F{f.Id}", vistos);
            await Desar(ClauVistos, vistos.ToList());
        }
        else if (versioInclosa > versioLocal)
        {
            // Hi ha una publicació nova: substitueix el que hi hagi aquí.
            (_materies, _activitats, _examens, _fitxes) = (inclosos.Materies, inclosos.Activitats, inclosos.Examens, inclosos.Fitxes);
        }

        if (versioLocal is null || versioInclosa > versioLocal)
        {
            _publicat = Canonic(inclosos);
            await js.InvokeVoidAsync("localStorage.setItem", ClauVersio, versioInclosa.ToString());
            await js.InvokeVoidAsync("localStorage.setItem", ClauPublicat, _publicat);
        }
        else
        {
            // Si s'ha publicat des d'aquí i encara no està desplegat, el repositori ja té el que es va publicar.
            _publicat = await js.InvokeAsync<string?>("localStorage.getItem", ClauPublicat) ?? Canonic(inclosos);
        }

        await DesarTot();
    }

    // Primera arrencada: els inclosos s'afegeixen o s'actualitzen, excepte els que s'han esborrat aquí.
    private static void Sincronitzar<T>(List<T> locals, List<T> inclosos, Func<T, string> clau, HashSet<string> vistos)
    {
        foreach (var item in inclosos)
        {
            var k = clau(item);
            var nou = vistos.Add(k);
            var i = locals.FindIndex(x => clau(x) == k);
            if (i >= 0) locals[i] = item; else if (nou) locals.Add(item);
        }
    }

    // Versió anterior: només verbs irregulars, a les claus "verbs" i "examens".
    private async Task MigrarVersioVerbs(HashSet<string> vistos)
    {
        var verbs = await Llegir<VerbAntic>("verbs");
        var examens = await Llegir<ExamenAntic>("examens");
        if (verbs.Count == 0 && examens.Count == 0) return;

        const string act = "verbs-irregulars";
        foreach (var e in examens.Where(e => !_examens.Any(x => x.ActivitatId == act && x.Numero == e.Numero)))
            _examens.Add(new Examen { ActivitatId = act, Numero = e.Numero, Descripcio = e.Descripcio });
        foreach (var v in verbs.Where(v => !_fitxes.Any(f => f.Id == v.Id)))
            _fitxes.Add(new Fitxa
            {
                Id = v.Id, ActivitatId = act, Examen = v.Examen,
                Valors = [v.Infinitive, v.PastSimple, v.PastParticiple, v.Traduccio]
            });

        foreach (var k in vistos.ToList())
        {
            if (k.StartsWith('V')) { vistos.Remove(k); vistos.Add("F" + k[1..]); }
            else if (k.StartsWith('E') && !k.Contains(':')) { vistos.Remove(k); vistos.Add($"E{act}:{k[1..]}"); }
        }

        await js.InvokeVoidAsync("localStorage.removeItem", "verbs");
        await js.InvokeVoidAsync("localStorage.removeItem", "examens");
    }

    private async Task<List<T>> Inclosos<T>(string nom) =>
        await http.GetFromJsonAsync<List<T>>($"data/{nom}.json") ?? [];

    private async Task<List<T>> Llegir<T>(string clau)
    {
        var json = await js.InvokeAsync<string?>("localStorage.getItem", clau);
        return string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<T>>(json) ?? [];
    }

    private async Task DesarTot()
    {
        await Desar(ClauMateries, _materies);
        await Desar(ClauActivitats, _activitats);
        await Desar(ClauExamens, _examens);
        await Desar(ClauFitxes, _fitxes);
    }

    private async Task Desar<T>(string clau, List<T> dades) =>
        await js.InvokeVoidAsync("localStorage.setItem", clau, JsonSerializer.Serialize(dades));

    private static void Substituir<T>(List<T> llista, T item, Predicate<T> mateix)
    {
        var i = llista.FindIndex(mateix);
        if (i >= 0) llista[i] = item; else llista.Add(item);
    }

    private class Copia
    {
        public List<Materia> Materies { get; set; } = [];
        public List<Activitat> Activitats { get; set; } = [];
        public List<Examen> Examens { get; set; } = [];
        public List<Fitxa> Fitxes { get; set; } = [];
    }

    private class VersioDades
    {
        public long Versio { get; set; }
    }

    private class VerbAntic
    {
        public Guid Id { get; set; }
        public string Infinitive { get; set; } = "";
        public string PastSimple { get; set; } = "";
        public string PastParticiple { get; set; } = "";
        public string Traduccio { get; set; } = "";
        public int Examen { get; set; }
    }

    private class ExamenAntic
    {
        public int Numero { get; set; }
        public string Descripcio { get; set; } = "";
    }
}
