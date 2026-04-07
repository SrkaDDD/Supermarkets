using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;

namespace SUPERMARKETS.Api.Services
{
    /// <summary>
    /// Jednom poziva Sonnet da kreira duboku hijerarhijsku taksonomiju namirnica
    /// i mapira sve RecipeIngredient na leaf grupe.
    /// Leaf grupa = bilo koji čvor bez djece, bez obzira na dubinu.
    /// </summary>
    public class IngredientTaxonomyService
    {
        private readonly SupermarketsContext _db;
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _http;

        public IngredientTaxonomyService(SupermarketsContext db, IConfiguration config, IHttpClientFactory http)
        {
            _db     = db;
            _config = config;
            _http   = http;
        }

        public async Task<string> BuildTaxonomyAsync()
        {
            // 1. Povuci sve jedinstvene nazive sastojaka
            var ingredients = await _db.RecipeIngredients
                .Select(r => new { r.Id, r.Name })
                .ToListAsync();

            if (!ingredients.Any())
                return "Nema sastojaka u bazi.";

            var names = ingredients.Select(i => i.Name).Distinct().OrderBy(n => n).ToList();
            var log = new StringBuilder();
            log.AppendLine($"[TAXONOMY] Počinjem sa {names.Count} jedinstvenih sastojaka...");

            // 2. Prompt za Sonnet — duboka taksonomija bez ograničenja broja nivoa
            var prompt = $@"Ti si iskusni kuvar i nutricionista koji kreira taksonomiju namirnica
za kuharsku aplikaciju na Balkanu (Bosna, Srbija, Crna Gora).

Evo liste SVIH namirnica iz recepata ({names.Count} jedinstvenih, abecednim redom):
{string.Join("\n", names.Select((n, i) => $"{i + 1}. {n}"))}

════════════════════════════════════════════════════════════
ZADATAK: Kreiraj DUBOKU hijerarhijsku taksonomiju i mapiraj SVE namirnice.
════════════════════════════════════════════════════════════

━━━ KLJUČNO PRAVILO — ZAMJENJIVOST ━━━
Dvije namirnice idu u ISTU leaf grupu SAMO ako bi prosječan kuvar
u Bosni/Srbiji/CG mogao koristiti jednu UMJESTO druge bez da jelo
postane neprepoznatljivo ili bitno drugačije po ukusu/teksturi.

✅ JESTE zamjena (idu zajedno u isti leaf):
- parmezan / grana padano / pečorino (tvrdi sirevi za ribanje)
- feta / bijeli sir (slani sirevi u salamuri)
- špagete / linguine (tanka dugačka tjestenina)
- penne / rigatoni (kratka tjestenina s rupom)
- fusilli / rotini (kratka uvijana tjestenina)
- bijeli pasulj / butera pasulj (bijele mahune — zamjenjive u varivima)
- limun / limeta (citrusna kiselost)
- spanać / blitva (kuhano tamnozeleno lisnato povrće)
- suvo meso / dimljena pečenica (sušeno dimljeno crveno meso)
- dimljena slanina / panceta (dimljene masne trakice svinjetine)
- basmati pirinač / jasmin pirinač (dugozrni aromatični pirinač)
- arborio / carnaroli pirinač (okrugli pirinač za rižoto)

❌ NIJE zamjena (MORAJU biti u RAZLIČITIM leaf grupama):
- raštan ≠ kupus (raštan = lisnato tamnozeleno, kupus = glava)
- raštan ≠ kelj ≠ brokoli ≠ karfiol (botanički srodni, ali potpuno različita upotreba)
- svježi kupus ≠ kiseli kupus (fermentisan vs svježe — drugačija kategorija!)
- šunka ≠ suvo meso (šunka = kuvana/parna, suvo meso = sušeno dimljeno)
- slanina ≠ šunka ≠ suvo meso (tri različita mesna proizvoda)
- zelena salata ≠ spanać (salata = sirova, spanać = kuhan)
- masline ≠ kukuruz (nemaju ništa zajedničko!)
- bijeli luk ≠ crni luk (drugačiji intenzitet i upotreba)
- pileća prsa ≠ pileći batak (bijelo vs tamno meso, drugačija tekstura)
- slatka pavlaka ≠ kisela pavlaka (potpuno drugačija upotreba)
- maslinovo ulje ≠ suncokretovo ulje (jako različiti ukusi!)
- pšenično brašno ≠ bademovo brašno ≠ besan brašno (nekompatibilna!)
- crveni pasulj ≠ bijeli pasulj (različite teksture i okus, uglavnom nezamjenjivi)
- sojin sos ≠ sos od ostriga ≠ ribji sos (potpuno različiti umami profili)

━━━ PRAVILA STRUCTURE ━━━
- Idi KOLIKO GOD DUBOKO je potrebno — nema ograničenja broja nivoa.
- Leaf čvor = čvor koji ima ""ingredients"" listu i nema ""children"".
- Leaf grupe treba da imaju 2–8 namirnica koje su STVARNO zamjenjive.
  Ako je namirnica jedinstvena i nezamjenjiva → leaf grupa samo za nju.
- level = dubina od korijena (root = 0, djeca roota = 1, itd.)
- Ne ograničavaj broj podkategorija — bolje 6 finijih nego 2 grube!
- name: snake_case bez dijakritika (š→s, č→c, ć→c, đ→d, ž→z)
- label: bosanski/srpski naziv, može imati dijakritike
- Nepoznate egzotične namirnice → ""ostalo_egzoticno""

━━━ SMJERNICE PO KATEGORIJAMA ━━━

MESO — obavezno duboka hijerarhija:
  Svježe svinjsko:
    - Krupni komadi bez kosti (but, plećka, šol, pečenica svježa)
    - Kostani komadi (rebra, kolenica, koljenica)
    - Vrat i kotlet za roštilj (vrat, kremenadle, kare, kotlet)
    - Mljeveno svinjsko
  Svježe goveđe/juneće:
    - Za brzo pečenje (biftek, entrecôte, rozbratna, ramstek)
    - Za sporo kuhanje/gulaš (juneće meso, prednje, pero, ossobuco)
    - Teletina (posebna — nježnija od goveđine)
    - Mljeveno goveđe (za ćufte, bolognese, punjenja)
  Pileće:
    - Pileća prsa (bijelo meso bez kosti)
    - Pileći batak i zabatak (tamno meso s kosti)
    - Cijela piletina / piletina za čorbu
  Ćureće i pačje:
    - Ćureća prsa, batak
    - Pačje meso
  Jagnjeće/ovčje:
    - Jagnjeći but i plećka
    - Jagnjeća rebra i kolenica
  Mesne prerađevine — OBAVEZNO razdvojiti:
    - Sušeno dimljeno crveno meso (suvo meso, dimljena pečenica, dimljeni vrat)
      [OVE SU ZAMJENJIVE međusobno — sušeno dimljeno svinjsko/goveđe]
    - Kuvana šunka i pršut (šunka kuvana, mortadela, pršut kuvani, barena pečenica)
      [OVE SU ZAMJENJIVE — blage kuvane prerađevine]
    - Dimljene masne trakice (dimljena slanina, barena slanina, panceta)
      [OVE SU ZAMJENJIVE — masne dimljene trakice za zapršku/umak]
    - Suhe kobasice (salama, čorizo, suđuk, kabanos, kulen)
    - Svježe kobasice (bratvurst, svježe kobasice, ćevapi od mesa)
    - Iznutrice (džigerica, bubrezi, srce, škembići)

SIR — razdvoji bar 5 leaf grupa:
  - Tvrdi za ribanje (parmezan, grana padano, pečorino, kaškaval tvrdi)
  - Polutvrdi rezani (edamer, gauda, ementaler, trapist, grijer)
  - Meki kremasti (maskarpone, krem sir, ricotta/rikota, quark, fromage frais)
  - Slani u salamuri (feta, bijeli sir, halloumi, kozji sir)
  - Svježi (mocarela/mozzarella — posebna kategorija!)
  - Domaći/balkanski sir (domaći sir, urda, skuta)
  - Dimljeni sir (dimljeni kačkavalj, dimljeni sir)

TJESTENINA — razdvoji po obliku I po tipu tijesta:
  Dugačka tjestenina:
    - Jajana dugačka (tagliatelle, papardelle, fettuccine)
    - Obična tanka dugačka (špagete, linguine, vermicelli, angel hair)
    - Široka plosnata (lasagna ploče, kore za lazanje)
  Kratka tjestenina:
    - Kratka s rupom/cjevičasta (penne, rigatoni, tortiglioni, cjevčice)
    - Uvijana kratka (fusilli, rotini, spirale, farfalle)
    - Mala (makaroni, gomiti, conchiglie, ditalini)
  Punjena tjestenina (ravioli, tortellini)
  Njoke (gnocchi — posebna kategorija)
  Azijska tjestenina:
    - Pšenična azijska (ramen, udon, lo mein)
    - Rižina/staklena (rižani rezanci, stakleni rezanci, vermicelli rižani)
    - Soba (heljdina)

PIRINAČ:
  - Dugozrni aromatični (basmati, jasmin)
  - Okrugli za rižoto (arborio, carnaroli, vialone nano)
  - Kratki bijeli (obični bijeli pirinač)
  - Smeđi/integralni pirinač
  - Crni/crveni pirinač
  - Ljepljivi azijski pirinač (sushi pirinač, tajlandski ljepljivi)

POVRĆE — kupusnjače OBAVEZNO razdvojiti:
  Kupusnjače:
    - Lisnate tamnozelene (raštan, kelj, kale) [RAŠTAN I KELJ SU ZAMJENJIVI!]
    - Glava kupusa svježa (bijeli kupus, crveni kupus) [zamjenjivi u kuhanju]
    - Cvjetne kupusnjače (brokoli, karfiol, romanesco)
    - Prokulice (brisel sprouts)
    - Kiseli kupus [POSEBNA LEAF — fermentisan, potpuno drugačija upotreba!]
  Lisnato povrće (NEkupusnjače):
    - Spanać i blitva (kuhani lisnatici — zamjenjivi u varivima)
    - Sirove salate (zelena salata, iceberg, endivija, lollo rosso)
    - Rukola i potočnica
  Korjenasto:
    - Krompir (posebna leaf — bijeli, žuti, crveni krompir su zamjenjivi)
    - Šargarepa i pastrnak (zamjenjivi u čorbama)
    - Korijen celera i peršuna (zamjenjivi u čorbama)
    - Rotkvica, rotkva, repa
    - Cvekla
  Plodovito povrće:
    - Slatke paprike (crvena, žuta, zelena paprika — zamjenjive)
    - Ljute paprike i čili (čili, feferoni, jalapeño, habanero)
    - Svježi paradajz (obični paradajz, trešnja paradajz — zamjenjivi u receptima)
    - Tikvice zelene
    - Bundeva i hokaido (zamjenjivi)
    - Patlidžan (posebna leaf)
    - Masline (POSEBNA LEAF — zelene i crne masline su zamjenjive međusobno)
    - Kukuruz (POSEBNA LEAF — ne miješati s maslinama!)
    - Bamija (posebna leaf)
  Mahunasto:
    - Bijele mahune (bijeli pasulj, butera) [zamjenjive!]
    - Crvene/tamne mahune (crveni pasulj, crni pasulj, azuki) [zamjenjive!]
    - Leblebija/slanutak (posebna leaf)
    - Grašak svježi ili zamrznuti
    - Boranija (posebna leaf)
    - Sočivo crveno (posebna leaf — brzo se kuha)
    - Sočivo zeleno/crno (posebna leaf — različito kuhanje od crvenog)
    - Soja i edamame
  Gljive:
    - Svježe kultivirane gljive (šampinjoni, bukovača)
    - Divlje gljive svježe (vrganj, lisičarka)
    - Suhe gljive (suhi vrganj, suhe šitake)
    - Azijske gljive (šitake svježe, enoki, nameko)

LUK — obavezno 4 različite leaf grupe:
  - Crni luk (žuti i bijeli crni luk — zamjenjivi)
  - Crveni luk (blažeg ukusa — posebna leaf)
  - Bijeli luk / češnjak (posebna leaf — jako intenzivan)
  - Mladi luk / vlašac (zamjenjivi za svježu dekoraciju)
  - Poriluk (posebna leaf — blaži, za kuhanje)

ULJE — OBAVEZNO razdvojiti:
  - Maslinovo ulje (ekstra djevičansko i obično — zamjenjivi)
  - Neutralna biljna ulja (suncokretovo, repičino, kukuruzno, palmino)
  - Azijska ulja s ukusom (sezam ulje, wok ulje)
  - Kokosovo ulje (posebna leaf)

SIR, MLIJEKO I MLIJEČNI PROIZVODI:
  Mlijeko:
    - Kravlje punomasno mlijeko
    - Biljno mlijeko (kokosovo mlijeko za kuhanje, sojino, bademovo, ovseno)
      [Napomena: kokosovo mlijeko za azijsku kuhinju = posebna leaf]
  Vrhnje i kisela pavlaka:
    - Slatko vrhnje / cooking cream (za umake i tučenje)
    - Kisela pavlaka i kiselo mlijeko (za dodavanje kiselosti — zamjenjivi)
    - Kajmak (posebna balkanska leaf)
  Maslac i mast:
    - Maslac (posebna leaf)
    - Svinjska mast i loj (zamjenjivi u balkanskim receptima)
    - Ghee / bistri maslac

VOĆE:
  - Limun i limeta (zamjenjivi za kiselost)
  - Pomorandža i mandarinca
  - Jabuka (za kuhanje — antonovka, Granny Smith — i desert jabuke su zamjenjive)
  - Kruška
  - Breskva i nektarina (zamjenjive)
  - Šljiva svježa
  - Trešnja i višnja (zamjenjive)
  - Jagode (posebna leaf)
  - Maline, kupine, borovnice (šumsko voće — zamjenjivo u desertima)
  - Mango (posebna leaf)
  - Ananas (posebna leaf)
  - Banana (posebna leaf)
  - Grožđe (posebna leaf)
  - Avokado (posebna leaf)
  Suvo voće:
    - Suhe šljive i suhe kajsije (zamjenjive za slatko-kiseli ukus)
    - Suho grožđe (rozine, sultanke, korint — zamjenjive)
    - Suhe smokve i datule (zamjenjive kao slatki dodatak)
    - Suhi brusnici i ostalo bobičasto suho voće

ORASI I SJEMENKE:
  - Orasi (orah europski — posebna leaf)
  - Lješnjak (posebna leaf — jači ukus od oraha)
  - Bademi (posebna leaf — dosta se koriste)
  - Kešu i makadamija (kremasti blaži orasi — zamjenjivi)
  - Kikiriki (posebna leaf — tehnički mahunar)
  - Pinjoli / borovi orasi (posebna leaf — mediteransko)
  - Sjemenke suncokreta i bundeve (zamjenjive)
  - Sjemenke lana i chia (zamjenjive — nutritivni dodaci)
  - Sezam sjemenke (posebna leaf — jak ukus)
  - Paste od orašastih (tahini, kikiriki puter, bademov puter — zamjenjive kao paste)

ZAČINSKO BILJE:
  Svježe mediteransko bilje:
    - Peršun svježi (i list i korijen — posebna leaf)
    - Bosiljak svježi (posebna leaf)
    - Origano, majčina dušica, ruzmarin, ložmarin (suho mediteransko — zamjenjivi)
    - Menta / nana (posebna leaf)
    - Lovorov list (posebna leaf)
    - Kopar / dill (posebna leaf)
  Azijsko svježe bilje:
    - Korijandar svježi
    - Lemongrass
    - Tajlandski bosiljak, kafir lime lišće
  Suho mljeveno bilje i začini:
    - Topli začini (cimet, kardamom, klinčić, muškatni oraščić, zvjezdasti anis)
    - Ljuti začini (čili u prahu, cayenne, paprika slatka u prahu, paprika ljuta)
    - Sjemenke za začine (kim/kumin, korijander sjemenke, anis sjemenke)
    - Mješavine začina (kari prah, garam masala, ras el hanout, baharat)
    - Kurkuma (posebna leaf — intenzivna boja i ukus)
    - Šafran (posebna leaf — najskuplji začin)

SOSEVI, PASTE I KONDIMENTI:
  Azijski sosevi:
    - Soja sos i tamari (zamjenjivi)
    - Sos od ostriga i sos od crnih pasulja (zamjenjivi u kineskoj kuhinji)
    - Ribji sos (posebna leaf — jako intenzivan)
    - Slatki čili sos i teriyaki (slatko-umami azijski — zamjenjivi)
  Paradajz proizvodi:
    - Svježi paradajz (u kuhinji, za sos)
    - Pelati i pasata (zamjenjivi — kuhani paradajz)
    - Koncentrat paradajza (posebna leaf — jačeg ukusa)
    - Ajvar (posebna leaf — balkanski)
  Paste i namazi:
    - Hummus (posebna leaf)
    - Paste azijske (miso, čili pasta, pasta od crnog pasulja, fermentisana pasta)
    - Harissa i čili paste (zamjenjive ljute paste)
  Kiseli krastavci i turšija:
    - Kiseli krastavci (posebna leaf)
    - Kapari (posebna leaf)

AZIJSKA I EGZOTIČNA HRANA:
  - Japanski proizvodi (nori, daši, mirin, sake, miso — po srodnosti)
  - Kineski proizvodi (bambusovi izdanci, water chestnuts, rice wine vinegar)
  - Indijski proizvodi (ghee, fenugreek, asafoetida, amchur)
  - Tajlandska hrana (fish sauce, galangal, nam pla, coconut cream)
  - Kokosovi proizvodi (kokosovo mlijeko, kokosova krema, suhi kokos)
  - Alge (nori, wakame, kombu — po srodnosti)

━━━ JSON FORMAT ━━━
Vrati SAMO čisti JSON, bez ikakvog teksta prije ili poslije, bez markdown blokova.
Svaki čvor ima: name, label, level, i ILI children ILI ingredients (ne oboje).
Leaf čvor = ima ingredients[], nema children[].
Interni čvor = ima children[], nema ingredients[].

Primjer duboke strukture:
{{""groups"":[
  {{""name"":""meso"",""label"":""Meso"",""level"":0,""children"":[
    {{""name"":""svjeze_meso"",""label"":""Svježe meso"",""level"":1,""children"":[
      {{""name"":""svinjsko_svjeze"",""label"":""Svježe svinjsko"",""level"":2,""children"":[
        {{""name"":""svinjski_vrat_roštilj"",""label"":""Svinjski vrat i kotlet"",""level"":3,
          ""ingredients"":[""svinjski vrat"",""kotlet"",""kremenadle"",""kare""]}}
      ]}}
    ]}},
    {{""name"":""mesne_preradevine"",""label"":""Mesne prerađevine"",""level"":1,""children"":[
      {{""name"":""suseno_dimljeno_crveno"",""label"":""Sušeno dimljeno crveno meso"",""level"":2,
        ""ingredients"":[""suvo meso"",""dimljena pečenica"",""dimljeni vrat""]}}
    ]}}
  ]}}
]}}";

            var apiKey = _config["Anthropic:ApiKey"]!;
            var client = _http.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(600);
            client.DefaultRequestHeaders.Add("x-api-key", apiKey);
            client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
            client.DefaultRequestHeaders.Add("anthropic-beta", "output-128k-2025-02-19");

            var reqBody = new
            {
                model       = "claude-sonnet-4-6",
                max_tokens  = 32000,
                temperature = 1,
                thinking    = new { type = "enabled", budget_tokens = 10000 },
                messages    = new[] { new { role = "user", content = prompt } }
            };

            log.AppendLine("[TAXONOMY] Šaljem Sonnetu (extended thinking + 32k tokens)...");
            var resp = await client.PostAsync(
                "https://api.anthropic.com/v1/messages",
                new StringContent(JsonSerializer.Serialize(reqBody), Encoding.UTF8, "application/json"));

            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync();
                log.AppendLine($"[TAXONOMY] Greška od Sonneta: {err}");
                return log.ToString();
            }

            var respStr  = await resp.Content.ReadAsStringAsync();
            var respJson = JsonSerializer.Deserialize<JsonElement>(respStr);

            // Izvuci text blok (ignorišemo thinking blok)
            var textContent = respJson.GetProperty("content")
                .EnumerateArray()
                .FirstOrDefault(c => c.GetProperty("type").GetString() == "text");
            var text  = textContent.GetProperty("text").GetString() ?? "";
            var clean = text.Replace("```json", "").Replace("```", "").Trim();

            log.AppendLine($"[TAXONOMY] Sonnet vratio {clean.Length} znakova.");

            // 3. Parse JSON
            JsonElement root;
            try { root = JsonSerializer.Deserialize<JsonElement>(clean); }
            catch (Exception ex)
            {
                log.AppendLine($"[TAXONOMY] JSON parse greška: {ex.Message}");
                log.AppendLine($"[TAXONOMY] Raw (prvih 500): {clean[..Math.Min(500, clean.Length)]}");
                return log.ToString();
            }

            // 4. Napravi rječnik naziv → RecipeIngredient.Id
            var ingredientMap = ingredients
                .GroupBy(i => i.Name.ToLower().Trim())
                .ToDictionary(g => g.Key, g => g.First().Id);

            int groupsCreated = 0, ingredientsMapped = 0;

            // 5. Rekurzivno snimi grupe (radi za bilo koji broj nivoa)
            async Task ProcessGroup(JsonElement groupEl, int? parentId)
            {
                var name  = groupEl.GetProperty("name").GetString()!;
                var label = groupEl.GetProperty("label").GetString()!;
                var level = groupEl.GetProperty("level").GetInt32();

                var group = new IngredientGroup
                {
                    Name     = name,
                    Label    = label,
                    Level    = level,
                    ParentId = parentId
                };
                _db.IngredientGroups.Add(group);
                await _db.SaveChangesAsync();
                groupsCreated++;

                // Leaf čvor — mapiraj sastojke
                if (groupEl.TryGetProperty("ingredients", out var ingArr))
                {
                    foreach (var ingEl in ingArr.EnumerateArray())
                    {
                        var ingName = ingEl.GetString()?.ToLower().Trim() ?? "";
                        if (ingredientMap.TryGetValue(ingName, out var rid))
                        {
                            var ri = await _db.RecipeIngredients.FindAsync(rid);
                            if (ri != null)
                            {
                                ri.GroupId = group.Id;
                                ingredientsMapped++;
                            }
                        }
                    }
                    await _db.SaveChangesAsync();
                }

                // Interni čvor — rekurzivno djeca
                if (groupEl.TryGetProperty("children", out var children))
                    foreach (var child in children.EnumerateArray())
                        await ProcessGroup(child, group.Id);
            }

            foreach (var g in root.GetProperty("groups").EnumerateArray())
                await ProcessGroup(g, null);

            // 6. Provjeri nemapirane
            var unmapped = await _db.RecipeIngredients
                .Where(r => r.GroupId == null)
                .Select(r => r.Name)
                .ToListAsync();

            log.AppendLine($"[TAXONOMY] Grupe kreirane: {groupsCreated}");
            log.AppendLine($"[TAXONOMY] Sastojci mapirani: {ingredientsMapped}/{ingredients.Count}");
            if (unmapped.Any())
                log.AppendLine($"[TAXONOMY] Nemapirani ({unmapped.Count}): {string.Join(", ", unmapped)}");
            else
                log.AppendLine("[TAXONOMY] Svi sastojci su mapirani!");

            return log.ToString();
        }

        public record LeafCache(string LeafList, HashSet<int> ValidIds);

        /// <summary>
        /// Učitaj sve grupe jednom i vrati LeafCache za batch mapiranje.
        /// </summary>
        public async Task<LeafCache?> BuildLeafCacheAsync()
        {
            var allGroups = await _db.IngredientGroups.ToListAsync();
            if (!allGroups.Any()) return null;

            var groupDict = allGroups.ToDictionary(g => g.Id);
            var childIds  = allGroups.Where(g => g.ParentId.HasValue)
                                     .Select(g => g.ParentId!.Value)
                                     .ToHashSet();
            var leaves = allGroups.Where(g => !childIds.Contains(g.Id)).ToList();
            if (!leaves.Any()) return null;

            string GetFullPath(int id)
            {
                var parts = new List<string>();
                var cur = id;
                while (true)
                {
                    if (!groupDict.TryGetValue(cur, out var g)) break;
                    parts.Insert(0, g.Label);
                    if (!g.ParentId.HasValue) break;
                    cur = g.ParentId.Value;
                }
                return string.Join(" → ", parts);
            }

            var leafList = string.Join("\n", leaves.Select(l => $"ID:{l.Id} | {GetFullPath(l.Id)}"));
            var validIds = leaves.Select(l => l.Id).ToHashSet();
            return new LeafCache(leafList, validIds);
        }

        /// <summary>
        /// Za jedan naziv proizvoda, Haiku nalazi odgovarajući IngredientGroup.Id (leaf).
        /// Koristi pre-build LeafCache da izbjegne reload grupe za svaki poziv.
        /// </summary>
        public async Task<int?> MapProductToGroupAsync(string productName, LeafCache? cache = null)
        {
            if (cache == null)
            {
                cache = await BuildLeafCacheAsync();
                if (cache == null) return null;
            }

            var leafPrompt = $@"Naziv proizvoda iz supermarketa: ""{productName}""

Lista kategorija (ID | puna putanja kategorije):
{cache.LeafList}

Koji ID kategorije NAJTAČNIJE odgovara ovom proizvodu?
Traži najtačniji match po vrsti namirnice.
Vrati SAMO broj (ID), bez ikakvog teksta.";

            var apiKey = _config["Anthropic:ApiKey"]!;
            var client = _http.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("x-api-key", apiKey);
            client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

            var reqBody = new
            {
                model      = "claude-haiku-4-5-20251001",
                max_tokens = 20,
                temperature = 0,
                messages   = new[] { new { role = "user", content = leafPrompt } }
            };

            var reqJson = JsonSerializer.Serialize(reqBody);

            // Retry do 4x za 429 rate limit (1s, 2s, 4s, 8s)
            for (int attempt = 0; attempt < 4; attempt++)
            {
                try
                {
                    if (attempt > 0)
                        await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)));

                    var body = new StringContent(reqJson, Encoding.UTF8, "application/json");
                    var resp = await client.PostAsync("https://api.anthropic.com/v1/messages", body);

                    if (resp.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                        continue; // retry

                    if (!resp.IsSuccessStatusCode) return null;

                    var text = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync())
                        .GetProperty("content")[0].GetProperty("text").GetString()?.Trim() ?? "";

                    var match = System.Text.RegularExpressions.Regex.Match(text, @"\d+");
                    if (match.Success && int.TryParse(match.Value, out var id) && cache.ValidIds.Contains(id))
                        return id;

                    return null;
                }
                catch { /* timeout ili greška */ }
            }

            return null;
        }
    }
}
