using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.Linq;
using System.Reflection;
using Microsoft.Win32;

namespace MHWildsFarmCheck
{
    public class FarmItem
    {
        public string Section;
        public string Name;
        public string Detail;
        public int Priority; // 0 optional, 1 medium, 2 high
        public FarmItem(string s, string n, string d, int p) { Section = s; Name = n; Detail = d; Priority = p; }
    }

    public class MonsterInfo
    {
        public string Name;
        public string Key;
        public MonsterInfo(string n, string k) { Name = n; Key = k; }
    }

    public class BuildDef
    {
        public string Id;
        public string Weapon;
        public string Name;
        public string Icon;
        public string Summary;
        public int MinHR = 100;
        public List<FarmItem> Items = new List<FarmItem>();
        public BuildDef(string id, string weapon, string icon, string name, string summary)
        { Id = id; Weapon = weapon; Icon = icon; Name = name; Summary = summary; }
        public override string ToString() { return Name + "  [HR" + MinHR + "+]"; }
        public BuildDef Add(string section, string name, string detail, int priority)
        { Items.Add(new FarmItem(section, name, detail, priority)); return this; }
    }

    public class AppConfig
    {
        public Dictionary<string, bool> Checked = new Dictionary<string, bool>();
        public string Weapon = "";
        public string BuildId = "";
        public string UpdateUrl = "";
        public bool AutoCheck = true;
        public string IgnoredUpdateVersion = "";
        public int HunterRank = 0;
        public bool AutoWatch = true;
        public string ExporterPath = "";
    }

    public static class Data
    {
        public const string SEC_ARMA = "1 · ARMA";
        public const string SEC_ARM = "2 · ARMADURA";
        public const string SEC_DEC = "3 · DECORACÕES";
        public const string SEC_TAL = "4 · TALISMÃ E MANTO";
        public const string SEC_FARM = "5 · ORDEM DE FARM";

        public static List<BuildDef> Builds = new List<BuildDef>();
        static Data()
        {
            // ---------------- TRANSMACHADO ----------------
            Builds.Add(new BuildDef("sa_resentment", "Transmachado", "◆", "DPS Resentment (solo, S-tier)",
                "Wicked Regnum Power Phial · Resentment 5 + Bad Blood · Attack Boost 5 · WEX 5 · Crit Boost 4")
                .Add(SEC_ARMA, "Wicked Regnum (Gogma Artian, Power Phial, Attack Focus)",
                    "Forjar Artian (2 Lâminas + 1 Dispositivo, infusões de ataque/elemento) com peças de investigações temperadas HR41+ → upgrade Gogma na Gemma → reforjar até fechar os rolls.", 2)
                .Add(SEC_ARMA, "Rolls da arma: Gore Magala's Tyranny + Lord's Soul",
                    "1 roll de set (Gore = 2ª peça pro Black Eclipse) + 1 de grupo (Lord's Soul = Guts). Reforjar na forja até vir os dois — é o farm principal, pode levar várias tentativas.", 2)
                .Add(SEC_ARMA, "Rolls de status: Attack ×3, Affinity EX, Sharpness EX+",
                    "Attack Focus já dá Power Phial. Sharpness EX sobe a afiação branca, o resto vai pra ataque/afinidade.", 2)
                .Add(SEC_DEC, "Decos da arma: Attack III · Critical III · Quickswitch/Handicraft",
                    "Attack + Crit ficam fixos; Quickswitch dá Rapid Morph 3. Farmar em investigações temperadas de rank alto / melding (HR100 libera melding alvo dos decos que não são Lv3).", 2)
                .Add(SEC_ARM, "Lagiacrus Helm β — Maximum Might 2",
                    "Forjar com material do Lagiacrus (temperado/investigações). Decos: Tenderizer [3] + Counter [2] + Protection [1].", 1)
                .Add(SEC_ARM, "Udra Miremail γ — Counterstrike 2 · Lord's Soul · Mutiny",
                    "Armadura γ do Arch-Tempered Nu Udra. Decos: Tenderizer [3] ×2.", 2)
                .Add(SEC_ARM, "Udra Mirebraces γ — Resentment 3",
                    "Arch-Tempered Nu Udra γ. Fecha o Resentment com 2× Furor nos slots da cintura.", 2)
                .Add(SEC_ARM, "Lagiacrus Coil β — WEX 1 · Maximum Might 1",
                    "Decos: Furor [2] ×2 (completa Resentment 5) + Steadfast [1].", 1)
                .Add(SEC_ARM, "Gore Greaves β — Antivirus 1 (peça Gore)",
                    "Decos: Chain [3] + Sane [1] ×2 (completa Antivirus 3 pro Black Eclipse).", 1)
                .Add(SEC_DEC, "Decos-chave da armadura: Tenderizer ×4 · Furor ×2 · Sane ×2 · Counter",
                    "Tenderizer fecha WEX 5, Furor fecha Resentment 5, Sane fecha Antivirus 3. Um deco Lv3 por vez nas investigações temperadas.", 1)
                .Add(SEC_TAL, "Golden Age Charm rolado (Attack Boost 2 + slots 1-1-W1)",
                    "Talismã rolado: salvar o roll com Attack Boost 2 e os 3 slots. Com um roll mais fraco, aceitar Attack Boost 3 na build.", 1)
                .Add(SEC_TAL, "Rocksteady Mantle", "Opcional/comfort: segura o combo nos offsets e parries. Trocar pelo Corrupted/Evasion se preferir.", 0)
                .Add(SEC_FARM, "1) Arma base Artian das investigações temperadas (HR41+)", "Farmar Lâminas/Dispositivos R8 nas investigações temperadas. Sem isso nem começa o Gogma.", 2)
                .Add(SEC_FARM, "2) Upgrade Gogma + loop de reforjar rolls (Gogmazios)", "Missões do Gogmazios dão o material volátil e a oricalcita pro reforjo. Repetir até Gore Tyranny + Lord's Soul + Attack/Affinity/Sharpness EX.", 2)
                .Add(SEC_FARM, "3) Arch-Tempered Nu Udra (peças γ) e Lagiacrus temperado", "Ordem: arma pronta → Udra γ → Lagi/Gore β → decos Lv3 → talismã rolado.", 1));

            Builds.Add(new BuildDef("sa_elemental", "Transmachado", "◆", "Elemental Gogmazios (multiplayer/farm)",
                "Mutual Hostility II · Agitator 5 · Burst 5 · Coalescence 3 via Bubbly Dance · Power Prolonger 3")
                .Add(SEC_ARMA, "Wicked Regnum Element Focus (Element Phial) — roll Gogmapocalypse",
                    "Artian de investigações temperadas HR41+ → Gogma Element Focus. O roll de set Gogmapocalypse é a 4ª peça do Mutual Hostility II (obrigatório nesta build).", 2)
                .Add(SEC_DEC, "Decos da arma: Quickswitch/[E] · Enhancer/[E] · Rzr Sharp/[E]",
                    "Rapid Morph 3 + Power Prolonger 3 + Razor Sharp 3 e o elemento casado (os 3 decos dão o elemento da arma). Trocar de elemento = trocar os 3 decos + forjar outra Wicked Regnum.", 2)
                .Add(SEC_DEC, "Elemento casado com o monstro (Fire Attack 3 / Dragon Attack 3…)",
                    "Fogo e Dragão são os principais (Gogmazios é fraco aos dois). Uma arma por elemento.", 1)
                .Add(SEC_ARM, "G. Fulgur Helm β (transcendido) — Agitator 2",
                    "Decos: Challenger [3] (fecha Agitator 5) + Protection [1]. Transcendência melhora os slots pra 3-1.", 1)
                .Add(SEC_ARM, "Mizutsune Mail β (transcendido) — Burst 1 · Bubbly Dance",
                    "Decos: Chain [3] ×2 (Burst 5 junto). É a peça Mizutsune pro Bubbly Dance ligar o Coalescence.", 1)
                .Add(SEC_ARM, "Gogmazios Vambraces α — Maximum Might 2 · Agitator 1",
                    "Peça Gogmazios α (não a β!). Decos: Mighty [2] + Protection [1].", 2)
                .Add(SEC_ARM, "Gogmazios Coil β — Burst 2 · Peak 1",
                    "Decos: Jumping [2] + Protection [1] + Steadfast [1].", 2)
                .Add(SEC_ARM, "Gogmazios Greaves β — Agitator 1 · Peak 2",
                    "Decos: Jumping [2] ×2 + Steadfast [1]. Fecha Peak Performance e o Mutual Hostility II com o roll da arma.", 2)
                .Add(SEC_TAL, "Talismã rolado com Coalescence 2 (slots 2-1)",
                    "Salvar roll com Coalescence. Sem ele, Coalescence 1 do Phoenix Jewel já liga pelo Bubbly Dance.", 1)
                .Add(SEC_FARM, "Farm: Gogmazios (3 peças + roll) → Transcendência Fulgur/Mizutsune → decos de elemento",
                    "As peças Gogmazios α/β vêm das missões do Gogmazios. Fulgur Helm β e Mizutsune Mail β são R6 e precisam de Transcendência.", 2));

            Builds.Add(new BuildDef("sa_budget", "Transmachado", "◆", "Sem Gogma — Resentment orçamento (pré-HR100)",
                "Nu Udra β ×4 · Resentment 5 + Bad Blood II · WEX 5 · Gríðr's Landmaker (veneno)") { MinHR = 41 }
                .Add(SEC_ARMA, "Gríðr's Landmaker (Rathian, veneno, slots 3-2-1)",
                    "Arma craftada R8, sem roll nenhum. Decos: Quickswitch/Handicraft [3] + Enhancer II [2] + Enhancer [1] (Rapid Morph 3 + Power Prolonger 3).", 2)
                .Add(SEC_ARM, "Udra Mirehelm β + Miremail β + Mirecoil β + Miregreaves β",
                    "Quatro peças Nu Udra β = Resentment 5 + Bad Blood II. Decos: Furor [2], Counter [2], Tenderizer [3] ×3, Protection/Steadfast.", 2)
                .Add(SEC_ARM, "G. Arkveld Vambraces β — WEX 2",
                    "Fecha o Weakness Exploit 5 junto com os Tenderizer. Decos: Protection [1] + Steadfast [1] ×2.", 1)
                .Add(SEC_TAL, "Leaping Charm III (Evade Extender 3)", "Talismã craftável, sem roll. Ajuda a reposicionar no Modo Espada.", 1)
                .Add(SEC_FARM, "Farm: Nu Udra em investigações → G. Arkveld Vambraces → decos Tenderizer/Furor", "Build pra treinar parry/offset até ter Gogma Artian e peças γ.", 1));

            // ---------------- LÂMINAS DUAS ----------------
            Builds.Add(new BuildDef("db_wex", "Lâminas Duais", "◆", "Meta WEX + Flayer (Gogma, pele macia)",
                "Arkveld γ ×4 · WEX 5 · Flayer 5 · Convert Element 3 · Latent Power 4 · Eternal Cusp de Dragão")
                .Add(SEC_ARMA, "Eternal Cusp (Gogma Artian de Dragão)",
                    "Artian forjado com 3 discos do mesmo elemento → upgrade Gogma. Rolls: Gogmapocalypse + Lord's Soul, Element Boost ×2, Affinity ×1, Sharpness EX ×1.", 2)
                .Add(SEC_DEC, "Decos da arma: Dragon/Crit Elem [3] · Sharp III [3] · Expert III [3]",
                    "Dragon Attack 3 + Critical Element + Razor Sharp/Protective Polish + Critical Eye. Pra outro elemento, uma Eternal Cusp por elemento trocando os decos de elemento.", 2)
                .Add(SEC_ARM, "Arkvulcan Helm γ — WEX 3", "Armadura γ do Arch-Tempered Arkveld. Decos: Counter [2] + Sprinter [1].", 2)
                .Add(SEC_ARM, "Arkvulcan Mail γ — Convert Element 3", "Decos: Throttle [3] (Latent Power) + Counter [2].", 2)
                .Add(SEC_ARM, "Arkvulcan Vambraces γ — Flayer 2 · WEX 2", "Decos: Medicine [1] ×2 (Recovery Up pro Hasten Recovery II).", 1)
                .Add(SEC_ARM, "Gogmazios Coil α — Burst 2 (2º ponto Gogmazios)", "Decos: Counter [2] + Medicine [1] + Sprinter [1].", 1)
                .Add(SEC_ARM, "Arkvulcan Greaves γ — Flayer 2", "Decos: Chain [3] + Flayer [3] (fecha Flayer 5 e Burst 3).", 2)
                .Add(SEC_TAL, "Power Charm III rolado (Latent Power 3)", "Talismã rolado com Latent Power 3. Mantle: Evasion (ou Corrupted).", 1)
                .Add(SEC_FARM, "Não usar em pele dura (HZV < 45): WEX e Flayer param de funcionar", "Pra monstro de pele dura (ex. Kushala), montar a variante Mind's Eye 3 + Agitator 5.", 1));

            Builds.Add(new BuildDef("db_hr100", "Lâminas Duais", "◆", "HR100 farmável — Wyvern Lovers",
                "Lord's Soul + Black Eclipse · WEX 5 · Crit Boost 5 · Coalescence 3 · Counterstrike 3 · sem Gogma rolado")
                .Add(SEC_ARMA, "Wyvern Lovers (Rathalos, fogo, 280 atk)",
                    "Arma craftada R8. Decos: Rzr Sharp/Handicraft [3] + Critical II [2] + Critical [1] (Crit Boost 5 + Razor Sharp 3).", 2)
                .Add(SEC_ARM, "Udra Mirehelm γ — Burst 3 · Lord's Soul",
                    "Arch-Tempered Nu Udra γ. Decos: Sane [1] ×2 + Physique [1].", 2)
                .Add(SEC_ARM, "Gore Mail α — Antivirus 1 (peça Gore)", "Decos: Tenderizer [3]. R6 — dá pra transcender o slot.", 1)
                .Add(SEC_ARM, "Dahaad Shardbraces γ — Coalescence 3 · WEX 1", "Decos: Counter [2].", 1)
                .Add(SEC_ARM, "Gore Coil β — Constitution 2 (2ª peça Gore)", "Decos: Tenderizer [3] + Counter [2] (fecha WEX 5 e Counterstrike 3).", 2)
                .Add(SEC_ARM, "Dahaad Shardgreaves γ — WEX 2", "Decos: Counter [2].", 1)
                .Add(SEC_TAL, "Counterattack Charm III (Adrenaline Rush 3)", "Talismã craftável, sem roll. Mantle: Corrupted.", 1)
                .Add(SEC_FARM, "Farm: AT Nu Udra γ + AT Jin Dahaad γ → Gore temperado → decos Tenderizer/Counter", "É o ponto de partida HR100 pra depois migrar pra Eternal Cusp Gogma da build meta.", 1));

            // ---------------- ESPADA LONGA ----------------
            Builds.Add(new BuildDef("ls_gore", "Espada Longa", "◆", "Gore Soul — crítico bruto (S-tier)",
                "Headsman's Hamus · WEX 5 · Agitator 5 · Crit Boost 5 · Maximum Might 3 · Black Eclipse + Guts")
                .Add(SEC_ARMA, "Headsman's Hamus (Gogma Artian, Attack Focus)",
                    "Artian → Gogma. Rolls obrigatórios: Gore Magala's Tyranny + Lord's Soul; Attack III ×2, Affinity EX, Sharpness EX, Element EX. Roll raro — é o gargalo do farm.", 2)
                .Add(SEC_DEC, "Decos da arma: Critical III ×2 · Expert III",
                    "Crit Boost 5 + Critical Eye 3. Elemento pouco importa nesta build (bruto).", 2)
                .Add(SEC_ARM, "Sororal Earrings α — Burst 1 (peça Gore)",
                    "Armadura Nadia (side quest nova do AT Arkveld). Decos: Tenderizer [3] + Sane [1] ×2 para o Black Eclipse 2pc com o roll da arma.", 2)
                .Add(SEC_ARM, "G. Fulgur Mail β (transcendido) — Maximum Might 1 · Second Wind",
                    "Decos: Challenger [3] + Mighty [2] + Sane [1].", 1)
                .Add(SEC_ARM, "G. Fulgur Vambraces β (transcendido) — Maximum Might 1",
                    "Decos: Tenderizer [3] ×2.", 1)
                .Add(SEC_ARM, "Dahaad Shardcoil γ — Agitator 3 · Lord's Soul", "Decos: Protection [1].", 1)
                .Add(SEC_ARM, "Duna Wildgreaves γ — Quick Sheathe 3 · Lord's Soul", "Decos: Tenderizer [3] + Protection [1] ×2.", 2)
                .Add(SEC_TAL, "Talismã com WEX 1 (Secret Charm rolado)", "Qualquer talismã com 1 ponto de WEX mantém o WEX 5 (o resto vem dos Tenderizer). Master's Touch 1 é bônus.", 1)
                .Add(SEC_FARM, "Sem o roll Gore+Lord's Soul: migrar pra build Gogmazios da Longa", "O roll duplo é muito raro. A alternativa elemental só exige o roll Gogmapocalypse.", 1));

            Builds.Add(new BuildDef("ls_gogma", "Espada Longa", "◆", "Gogmazios Elemental (farm do Gogmazios)",
                "Mutual Hostility II · Burst 5 · Peak Performance 5 · Maximum Might 3 · Quick Sheathe 3")
                .Add(SEC_ARMA, "Headsman's Hamus Element Focus — roll Gogmapocalypse",
                    "Uma por elemento (Dragão e Fogo são as que o autor usa). Decos: Dragon/Crit Elem ou Blaze/Crit Elem + Critical III + Expert III.", 2)
                .Add(SEC_ARM, "G. Ebony Helm β (transcendido) — Burst 2 · Burst Boost",
                    "Decos: Chain [3] + Sheath [1]. Transcendência leva o slot pra 3-1.", 1)
                .Add(SEC_ARM, "G. Fulgur Mail β (transcendido) — Maximum Might 1 · Second Wind",
                    "Decos: Tenderizer [3] + Flawless [2] + Sheath [1].", 1)
                .Add(SEC_ARM, "Gogmazios Vambraces α — Maximum Might 2", "Decos: Flawless [2] + Sheath [1].", 2)
                .Add(SEC_ARM, "Gogmazios Coil α — Burst 2 · Peak 1", "Decos: Counter [2] + Protection [1] ×2.", 2)
                .Add(SEC_ARM, "Gogmazios Greaves β — Peak 2 · Agitator 1", "Decos: Tenderizer [3] + Counter [2] + Protection [1].", 2)
                .Add(SEC_TAL, "Exploiter Charm III (WEX 3 craftável)", "Sem roll. Fecha o WEX 5 junto dos Tenderizer. Mantle: Rocksteady.", 1));

            // ---------------- ESPADÃO ----------------
            Builds.Add(new BuildDef("gs_rawgore", "Espadão", "◆", "Raw Gore — melhor craftada / situacional",
                "WEX 5 · Agitator 5 · Offensive Guard 3 · Focus 3 · Black Eclipse · Sem depender de roll Gogma")
                .Add(SEC_ARMA, "OPÇÃO A — Immolator Blade (Sleep 400, solo)",
                    "Craftada R8, 960 atk, +15% afinidade, branca, slots 3-2-1. Vem com Offensive Guard 2 intrínseco. Solo: dorme o monstro e o TCS que acorda pega dano dobrado.", 1)
                .Add(SEC_ARMA, "OPÇÃO B — Düsterstolz (Gore, uso geral)",
                    "Craftada R8, 1008 atk, Dragon 400, +20% afinidade, branca. A afinidade alta segura os críticos sem depender de deco. Decos: Critical III + Focus III + o terceiro pro seu gosto.", 2)
                .Add(SEC_ARMA, "OPÇÃO C — Ostrak Oblivion (Gogma, build meta comfort)",
                    "Só se for farmar Gogma Artian: Attack Focus, rolls Gore Tyranny + Sharpness EX + Affinity EX + Attack EX. Decos comfort: Guardian/Shield/Focus + Handicraft.", 0)
                .Add(SEC_DEC, "Decos da arma (qualquer opção): Critical Boost + Focus 3",
                    "Focus 3 acelera o charge do TCS — é a skill de arma mais importante do Espadão. Manter pelo menos 1 Focus mesmo na build de DPS.", 2)
                .Add(SEC_ARM, "Arkvulcan Helm γ — WEX 3", "Arch-Tempered Arkveld γ. Decos: Counter [2] + Protection [1].", 2)
                .Add(SEC_ARM, "Dahaad Shardmail γ — Agitator 2", "Decos: Counter [2] ×2.", 1)
                .Add(SEC_ARM, "Arkvulcan Vambraces γ — WEX 2 · Flayer 2", "Decos: Protection [1] ×2.", 1)
                .Add(SEC_ARM, "Dahaad Shardcoil γ — Agitator 3", "Decos: Steadfast [1].", 1)
                .Add(SEC_ARM, "Gore Greaves β — Antivirus 1 (peça Gore)",
                    "Com outra peça Gore na armadura fecha o Black Eclipse sem roll da arma. Decos: Chain [3] + Sane [1] ×2 (Antivirus 3).", 1)
                .Add(SEC_TAL, "Talismã com Attack Boost / WEX", "Golden Age rolado (AB/Guard) é a versão comfort; versão DPS troca os decos Guardian/Shield por Critical/Attack mantendo Focus. Mantle: Rocksteady.", 1)
                .Add(SEC_FARM, "Evitar as de maior ataque bruto: Grimslayer (1200, azul, −20%)", "Afiação azul e afinidade negativa perdem na hunt real sem Handicraft/Sharpness. As brancas acima ganham no uso prático.", 1));

            // ---------------- MARTELO ----------------
            Builds.Add(new BuildDef("ham_eclipse", "Martelo", "◆", "Black Eclipse — crítico bruto",
                "Attack Boost 5 · Crit Boost 5 · WEX 5 · Maximum Might 3 · Counterstrike 3 · Black Eclipse + Guts")
                .Add(SEC_ARMA, "Bound Admonition (Gogma Artian, Attack Focus)",
                    "Rolls: Gore Magala's Tyranny + Lord's Soul, Attack EX ×2, Attack III ×2, Sharpness EX. Decos: Critical III ×2 + Charge Up/Attack [3].", 2)
                .Add(SEC_ARM, "G. Fulgur Helm β (transcendido) — Agitator 2 · Second Wind",
                    "Decos: Tenderizer [3] + Sane [1].", 1)
                .Add(SEC_ARM, "Udra Miremail γ — Counterstrike 2 · Lord's Soul", "Decos: Tenderizer [3] ×2. Mesma peça da build de Transmachado — farm compartilhado.", 2)
                .Add(SEC_ARM, "Gogmazios Vambraces α — Maximum Might 2", "Decos: Counter [2] + Sane [1].", 1)
                .Add(SEC_ARM, "Gore Coil α — Antivirus 1 · Constitution 2 (peça Gore)", "Decos: Chain [3] + Brace [1].", 1)
                .Add(SEC_ARM, "Dahaad Shardgreaves γ — WEX 2 · Lord's Soul", "Decos: Mighty [2].", 1)
                .Add(SEC_TAL, "Golden Age Charm rolado (Attack Boost 3 + slots)", "Mesmo talismã da SA Resentment — um roll bom serve pras duas. Mantle: Corrupted.", 1));

            // ---------------- BERRANTE ----------------
            Builds.Add(new BuildDef("hh_udra", "Berrante de Caça", "◆", "Udra Ebony — DPS Burst/Agitator",
                "Burst 5 + Burst Boost II · Agitator 5 · Attack Boost 4 · Counterstrike 3 · Maximum Might 3 · Bad Blood I + Guts")
                .Add(SEC_ARMA, "Onyx Choros (Gogma Artian, Attack Focus) — uma por elemento",
                    "Rolls: Ebony Odogaron's Power + Lord's Soul, Sharpness EX, Attack EX ×2, Attack III ×2, Affinity II. Decos: Sonorous/Attack [3] (Horn Maestro) + Attack III [3] + Dragon/Handicraft [3] (trocar o de elemento).", 2)
                .Add(SEC_ARM, "G. Ebony Helm β (transcendido) — Burst 2 · Burst Boost",
                    "Decos: Flayer [3] + Protection [1].", 1)
                .Add(SEC_ARM, "Udra Miremail γ — Counterstrike 2 · Lord's Soul · Bad Blood",
                    "Decos: Challenger [3] ×2. Peça compartilhada com a build de Transmachado.", 2)
                .Add(SEC_ARM, "G. Ebony Braces β (transcendido) — Burst 1",
                    "Decos: Counterattack [3] + Mighty [2].", 1)
                .Add(SEC_ARM, "Gogmazios Coil α — Burst 2 · Peak 1", "Decos: Mighty [2] + Protection [1] ×2.", 1)
                .Add(SEC_ARM, "Udra Miregreaves γ — Resentment 2 · Lord's Soul · Bad Blood",
                    "Decos: Mighty [2]. Fecha Maximum Might 3 e o Guts com o roll da arma.", 1)
                .Add(SEC_TAL, "Challenger Charm III (Agitator 3 craftável)", "Fecha Agitator 5 com os Challenger. Mantle: Rocksteady.", 1)
                .Add(SEC_FARM, "Lembrete: melodias são a rotação — manter Attack Up etc. ligados é metade do DPS",
                    "Como secundária de troca rápida o Berrante rende menos (retocar melodias). Como arma principal ou buffer do time, brilha.", 1));

            Builds.Add(new BuildDef("sns_elemental", "Espada e Escudo", "◆", "Elemental Gogmazios (farm)",
                "Mutual Hostility II · Burst 5 · WEX 5 · Offensive Guard 3 · Guard Up 3 · Peak 5")
                .Add(SEC_ARMA, "Kyrie Verd (Gogma Artian, Element Focus) — roll Gogmapocalypse",
                    "Uma por elemento (Fogo e Dragão pro Gogmazios). Artian de investigações temperadas HR41+ → Gogma. Decos: Guardian/[E] + Crit Elem/[E] + Shield/[E].", 2)
                .Add(SEC_DEC, "Decos da arma: Guardian/Blaze · Crit Elem/Blaze · Shield/Blaze",
                    "Offensive Guard 3 + Critical Element 3 + Guard Up 3 + Fire Attack 3. Trocar de elemento = trocar os 3 decos [E].", 2)
                .Add(SEC_ARM, "G. Ebony Helm β (transcendido) — Burst 2",
                    "Decos: Chain [3] + Protection [1].", 1)
                .Add(SEC_ARM, "G. Fulgur Mail β (transcendido) — Maximum Might 1 · Second Wind",
                    "Decos: Tenderizer [3] + Mighty [2] + Protection [1].", 1)
                .Add(SEC_ARM, "Gogmazios Vambraces α — Maximum Might 2", "Decos: Flawless [2] + Protection [1].", 2)
                .Add(SEC_ARM, "Gogmazios Coil α — Burst 2 · Peak 1", "Decos: Flawless [2] + Steadfast [1] ×2.", 2)
                .Add(SEC_ARM, "Gogmazios Greaves β — Peak 2", "Decos: Tenderizer [3] + Jumping [2] + Steadfast [1]. Fecha Mutual Hostility II com o roll da arma.", 2)
                .Add(SEC_TAL, "Exploiter Charm III (WEX 3 craftável)", "Sem roll. Fecha WEX 5 com os Tenderizer. Mantle: Rocksteady.", 1));

            Builds.Add(new BuildDef("lance_dps", "Lança", "◆", "DPS — Binding Counter",
                "WEX 5 · Agitator 5 · Critical Eye 5 · Maximum Might 3 · Offensive Guard 3 · Black Eclipse + Guts")
                .Add(SEC_ARMA, "Aether Pike (Gogma Artian, Attack Focus) — roll Gore Magala's Tyranny",
                    "Decos: Critical III [3] + Guardian/Ironwall [3] + Expert III [3] (Crit Boost 3 + Offensive Guard 3 + Critical Eye).", 2)
                .Add(SEC_ARM, "Arkvulcan Helm γ — WEX 3", "Decos: Mighty [2] + Shockproof [1].", 2)
                .Add(SEC_ARM, "Dahaad Shardmail γ — Agitator 2 · Binding Counter", "Decos: Mighty [2] ×2.", 1)
                .Add(SEC_ARM, "Arkvulcan Vambraces γ — WEX 2 · Flayer 2", "Decos: Protection [1] ×2.", 1)
                .Add(SEC_ARM, "Dahaad Shardcoil γ — Agitator 3", "Decos: Protection [1].", 1)
                .Add(SEC_ARM, "Gore Greaves β — Antivirus 1 (peça Gore)", "Decos: Chain [3] + Sane [1] ×2 (Antivirus 3 pro Black Eclipse).", 1)
                .Add(SEC_TAL, "Talismã rolado: Critical Eye 2 + Evade Extender (Historical Charm)",
                    "Salvar roll com Critical Eye 2 e slot Lv2. Mantle: Rocksteady.", 1));

            Builds.Add(new BuildDef("gl_fullburst", "Lança-Canhão", "◆", "Full Burst — dano primeiro",
                "Artillery 3 · Load Shells 2 · Burst 5 + Burst Boost II · Agitator 5 · Guard 3/Guard Up 3")
                .Add(SEC_ARMA, "Auguring Omen (Gogma Artian, Attack Focus, Normal) — rolls Ebony + Lord's Soul",
                    "Uma por elemento. Decos: Blaze/Ironwall [3] + Magazine/Ironwall [3] (Load Shells 2) + Shield/Ironwall [3] (Guard Up 3).", 2)
                .Add(SEC_ARM, "G. Ebony Helm β (transcendido) — Burst 2 · Burst Boost", "Decos: Chain [3] + Sheath [1].", 1)
                .Add(SEC_ARM, "Dahaad Shardmail γ — Agitator 2 · Binding Counter", "Decos: Jumping [2] ×2 (Evade Extender).", 1)
                .Add(SEC_ARM, "G. Ebony Braces β (transcendido) — Burst 1", "Decos: Flayer [3] + Jumping [2].", 1)
                .Add(SEC_ARM, "Dahaad Shardcoil γ — Agitator 3", "Decos: Sheath [1].", 1)
                .Add(SEC_ARM, "G. Ebony Greaves α (transcendido) — Burst Boost (4º ponto)",
                    "Decos: Flayer [3] + Sheath [1]. Fecha Burst Boost II com o roll da arma.", 2)
                .Add(SEC_TAL, "Talismã rolado: Artillery 3 + Burst 1 (Secret Charm)", "Salvar roll com Artillery 3 e slot Lv2. Mantle: Rocksteady.", 1)
                .Add(SEC_FARM, "Atenção: os rolls Ebony Odogaron + Lord's Soul são o gargalo", "Sem os dois rolls no Gogma, a build perde Burst Boost II e Guts. Reforjar é o farm principal.", 2));

            Builds.Add(new BuildDef("cb_gogma", "Machado Carregado", "◆", "Gog Coalescence — Savage Axe elemental",
                "Mutual Hostility II · Coalescence 3 (Bubbly Dance) · Burst 5 · Agitator 5 · Load Shells 2 · Rapid Morph 3")
                .Add(SEC_ARMA, "Promised Abyss (Gogma Artian, Element Focus) — roll Gogmapocalypse",
                    "Uma por elemento (Fogo/Dragão). Decos: Blaze/Ironwall [3] + Quickswitch/Ironwall [3] + Shield/Ironwall [3] (Rapid Morph 3 + Guard Up 3).", 2)
                .Add(SEC_ARM, "G. Fulgur Helm β (transcendido) — Agitator 2 · Second Wind",
                    "Decos: Chain [3] + Protection [1].", 1)
                .Add(SEC_ARM, "Mizutsune Mail β (transcendido) — Burst 1 · Bubbly Dance",
                    "Decos: Chain [3] + Challenger [3]. Peça Mizutsune pro Bubbly Dance (Coalescence sem apanhar).", 2)
                .Add(SEC_ARM, "Gogmazios Vambraces α — Maximum Might 2", "Decos: Phoenix [2] + Sheath [1].", 2)
                .Add(SEC_ARM, "Gogmazios Coil β — Burst 2 · Bubbly Dance", "Decos: Phoenix [2] + Sheath [1] ×2 (Coalescence 3 com os 3 Phoenix).", 2)
                .Add(SEC_ARM, "Gogmazios Greaves β — Agitator 1 · Peak 2", "Decos: Flayer [3] + Mighty [2] + Shockproof [1]. Fecha Mutual Hostility II.", 2)
                .Add(SEC_TAL, "Talismã rolado: Load Shells 2 + slot Lv2 (Historical Charm)",
                    "Salvar roll com Load Shells 2. Mantle: Rocksteady.", 1));

            Builds.Add(new BuildDef("ig_gore", "Glaive-Inseto", "◆", "Gore Flayer — feridas + conforto",
                "Flayer 5 · WEX 5 · Antivirus 3 · Convert Element 3 · Evade Window 5 · Hasten Recovery II + Guts")
                .Add(SEC_ARMA, "Limbo Llor (Gogma Artian, Attack Focus) — rolls Gore Tyranny + Lord's Soul",
                    "Decos: Dragon/Handicraft [3] + Enhancer/Handicraft [3] (Power Prolonger 3) + Flight/Expert [3]. Trocar elemento = trocar o Dragon/Handicraft.", 2)
                .Add(SEC_ARM, "Arkvulcan Helm γ — WEX 3", "Decos: Evasion [2] + Protection [1].", 2)
                .Add(SEC_ARM, "Arkvulcan Mail γ — Convert Element 3", "Decos: Flayer [3] + Evasion [2].", 2)
                .Add(SEC_ARM, "Arkvulcan Vambraces γ — Flayer 2 · WEX 2", "Decos: Protection [1] ×2.", 1)
                .Add(SEC_ARM, "Sororal Coil α — Burst 2 (peça Gore)", "2ª peça Gore pro Black Eclipse. Sem slots — o valor é o bônus.", 1)
                .Add(SEC_ARM, "Arkvulcan Greaves γ — Flayer 2", "Decos: Chain [3] ×2. Fecha Flayer 5 + Hasten Recovery II com as outras 3 peças γ.", 2)
                .Add(SEC_TAL, "Talismã rolado: Antivirus 2 + Evade Window 2 (slots 2-1)",
                    "Salvar roll com Antivirus 2/Evade Window 2. Mantle: Rocksteady.", 1));

            Builds.Add(new BuildDef("lbg_gogma", "Besta Leve", "◆", "Gogmazios Coalescence — elemental",
                "Mutual Hostility II · Coalescence 3 · WEX 5 · Tetrad Shot 3 · Opening Shot 3 · Bubbly Dance")
                .Add(SEC_ARMA, "Bethorned Agony (Gogma Artian, Element Focus) — roll Gogmapocalypse",
                    "Uma por elemento. Decos: Blaze/Precise [3] + Bandolier/Precise [3] + Crit Element/Precise [3]. Mods: Element Ammo Powder + Rapid-Fire Magazine + Adhesive Ammo.", 2)
                .Add(SEC_ARM, "G. Fulgur Helm β (transcendido) — Agitator 2 · Second Wind", "Decos: Tenderizer [3] + Protection [1].", 1)
                .Add(SEC_ARM, "Mizutsune Mail β (transcendido) — Burst 1 · Bubbly Dance", "Decos: Tenderizer [3] ×2.", 2)
                .Add(SEC_ARM, "Gogmazios Vambraces α — Maximum Might 2", "Decos: Phoenix [2] + Protection [1].", 2)
                .Add(SEC_ARM, "Gogmazios Coil β — Burst 2 · Peak 1", "Decos: Phoenix [2] + Protection [1] + Growth [1].", 2)
                .Add(SEC_ARM, "Gogmazios Greaves β — Agitator 1 · Peak 2", "Decos: Tenderizer [3] + Phoenix [2] + Shockproof [1]. Fecha Mutual Hostility II + Coalescence 3.", 2)
                .Add(SEC_TAL, "Talismã rolado: Opening Shot 3 + WEX 1 (Secret Charm)", "Salvar roll com Opening Shot 3 e slot Lv2 (Mighty). Mantle: Corrupted (ou Rocksteady).", 1));

            Builds.Add(new BuildDef("hbg_spread", "Besta Pesada", "◆", "Seregios Spread 3 — recarrega desviando",
                "Opening Shot 3 · Agitator 5 · Maximum Might 3 · Antivirus 3 · Black Eclipse + Second Wind (sem Gogma)")
                .Add(SEC_ARMA, "Insurrection Cannon (Seregios, craftada R8)",
                    "Bladescale Loading + Evading Reload intrínsecos: recarrega desviando. Decos: Opener/Precise [3] + Critical II [2] + Precise [1]. Mods: Spread Ammo Magazine + Standard Mode Upgrade. Sem roll Gogma.", 2)
                .Add(SEC_ARM, "G. Fulgur Helm β (transcendido) — Agitator 2 · Second Wind", "Decos: Challenger [3] + Sane [1].", 1)
                .Add(SEC_ARM, "Gore Mail β — Evade Window 2 (peça Gore)", "Decos: Chain [3] + Sane [1].", 1)
                .Add(SEC_ARM, "Gogmazios Vambraces α — Maximum Might 2", "Decos: Earplugs [2] + Sane [1].", 1)
                .Add(SEC_ARM, "Lagiacrus Coil β — WEX 1 · Maximum Might 1", "Decos: Earplugs [2] + Jumping [2] + Shockproof [1].", 1)
                .Add(SEC_ARM, "Sororal Boots α — Partbreaker 1 (2ª peça Gore)", "Decos: Challenger [3] + Jumping [2]. Fecha Black Eclipse + Antivirus 3.", 1)
                .Add(SEC_TAL, "Counterattack Charm III (Adrenaline Rush 3 craftável)", "Sem roll. Mantle: Evasion — esquiva também recarrega com esta arma.", 1)
                .Add(SEC_FARM, "Dica: coma comida de Azuz (Turbid Shrimp) pra Evade Window 5 na refeição", "A build fecha Evade Window 2 no gear; o resto vem da comida.", 0));

            Builds.Add(new BuildDef("bow_golden", "Arco", "◆", "Golden Age Elemental — uso geral",
                "WEX 5 · Agitator 5 · Critical Eye 3 · Element Attack 3 · Antivirus 3 · Black Eclipse + Scorcher + Mutual Hostility I")
                .Add(SEC_ARMA, "Calamitous Angel (Gogma Artian, Element Focus) — roll Gore Magala's Tyranny",
                    "Uma por elemento. Decos: Bolt/Bandolier [3] (trocar pelo elemento atual) + Critical III [3] + Spread [3]. Rolls: Element EX ×2, Attack EX ×2.", 2)
                .Add(SEC_DEC, "Constitution 4 + Stamina Surge 2 (conforto do Arco)",
                    "Physique [1] ×4 + Refresh [2] ×2 nas peças: sem isso o Arco não sustenta o tiro carregado.", 2)
                .Add(SEC_ARM, "Sororal Earrings α — Burst 1 (peça Gore)", "Decos: Tenderizer [3] + Physique [1] ×2.", 2)
                .Add(SEC_ARM, "Gogmazios Mail β — Adrenaline 2 · Gogmapocalypse + Scorcher", "Decos: Tenderizer [3] + Counter [2].", 1)
                .Add(SEC_ARM, "G. Rathalos Vambraces β (transcendido) — WEX 1 · Scorcher", "Decos: Tenderizer [3] + Refresh [2] + Physique [1].", 1)
                .Add(SEC_ARM, "Dahaad Shardcoil γ — Agitator 3", "Decos: Physique [1].", 1)
                .Add(SEC_ARM, "Gogmazios Greaves α — Agitator 1 · Peak 2", "Decos: Challenger [3] + Refresh [2] + Sane [1].", 1)
                .Add(SEC_TAL, "Golden Age Charm rolado: Critical Eye 3 + WEX 1 (slots 1-1-W1)",
                    "Salvar roll com Critical Eye 3; o slot de arma leva Critical [1] pro Crit Boost 4. Mantle: Evasion.", 1));

            // ---------------- PROGRESSÃO (recomendadas pelo HR) ----------------
            Builds.Add(new BuildDef("sa_early", "Transmachado", "◆", "Início do High Rank (set R6)",
                "Fond Farewell I (água) · Power Prolonger 3 · Burst 3 + Counterstrike 3 · sem Gogma, sem Arch-Tempered")
                { MinHR = 21 }
                .Add(SEC_ARMA, "Fond Farewell I (Mizutsune, craftada R6)",
                    "Decos: Enhancer II [2] + Enhancer [1] (Power Prolonger 3). Slot 2-1-1 — completar com o que tiver.", 2)
                .Add(SEC_ARM, "G. Rathalos Helm β", "Decos: Counter Jewel ×2.", 1)
                .Add(SEC_ARM, "Mizutsune Mail β", "Decos: Counter Jewel. Rathalos Flare + Mizutsune Prowess (2pc cada).", 1)
                .Add(SEC_ARM, "G. Rathalos Vambraces β", "Peça Rathalos β do set R6.", 1)
                .Add(SEC_ARM, "Blango Coil β", "Peça de cintura do set R6.", 1)
                .Add(SEC_ARM, "Mizutsune Greaves β", "Decos: Challenger Jewel.", 1)
                .Add(SEC_TAL, "Exploiter Charm III", "Talismã craftável (pede Hunter Symbol III). Mantle: qualquer um.", 1)
                .Add(SEC_FARM, "Farm: Guardian Rathalos/Mizutsune R6 → decos Enhancer/Counter → recompensa sobrando vira mingau pro HR41+",
                    "Quando bater HR41, troca pra build Sem Gogma (Nu Udra β); no HR100, pras metas Resentment/Elemental.", 1));

            Builds.Add(new BuildDef("db_hr21", "Lâminas Duais", "◆", "Progressão HR21–40",
                "Wyvern Lovers · Burst 4 + Burst Boost · Crit Boost 5 · Adrenaline Rush 2 (troca pro HR41 ao chegar lá)")
                { MinHR = 21 }
                .Add(SEC_ARMA, "Wyvern Lovers (Rathalos, fogo)",
                    "Decos: Critical II [2] (Crit Boost 5) + Blaze [1]. Slot 3-3-1 vazio no vídeo — preencher quando der.", 2)
                .Add(SEC_ARM, "G. Ebony Helm β — Burst 2", "Decos: livres por enquanto.", 1)
                .Add(SEC_ARM, "Rathalos Mail β — Adrenaline Rush 2", "Decos: livres por enquanto.", 1)
                .Add(SEC_ARM, "G. Ebony Braces β — Burst 1", "Decos: livres por enquanto.", 1)
                .Add(SEC_ARM, "G. Ebony Coil β — Burst 1", "Decos: livres por enquanto.", 1)
                .Add(SEC_ARM, "Rathalos Greaves β — Evade Window 2", "Decos: livres por enquanto.", 1)
                .Add(SEC_TAL, "Talismã: o melhor que tiver (prioridade Adrenaline/WEX/Counterstrike)",
                    "Sem talismã obrigatório nesta faixa. Mantle: Corrupted.", 1));

            Builds.Add(new BuildDef("db_hr41", "Lâminas Duais", "◆", "Progressão HR41 — Black Eclipse II",
                "4× Gore · Black Eclipse II · Antivirus 3 · Crit Boost 5 · Adrenaline Rush 3")
                { MinHR = 41 }
                .Add(SEC_ARMA, "Wyvern Lovers (Rathalos, fogo)", "Decos: Critical II [2] + Blaze [1].", 2)
                .Add(SEC_ARM, "Gore Helm β — Evade Window 1 · Gore 1/4", "Decos: livres (preencher ao farmar).", 1)
                .Add(SEC_ARM, "Gore Mail α — Antivirus 1 (Gore 2/4)", "Decos: livres por enquanto.", 1)
                .Add(SEC_ARM, "G. Arkveld Vambraces β — WEX 2", "Decos: livres por enquanto.", 1)
                .Add(SEC_ARM, "Gore Coil β — Constitution 2 (Gore 3/4)", "Decos: livres por enquanto.", 1)
                .Add(SEC_ARM, "Gore Greaves β — Antivirus 1 (Gore 4/4 = Black Eclipse II)",
                    "Decos: Sane [1] (completa Antivirus 3).", 2)
                .Add(SEC_TAL, "Counterattack Charm III (Adrenaline Rush 3)", "Craftável, sem roll. Mantle: Corrupted.", 1));

            Builds.Add(new BuildDef("ls_hr40", "Espada Longa", "◆", "Progressão HR40–100",
                "Stahlrecht + Critical Element 3 · WEX 5 · Maximum Might 3 · Quick Sheathe 3 · Black Eclipse")
                { MinHR = 40 }
                .Add(SEC_ARMA, "Stahlrecht (Gore Magala, dragão, +20% afinidade)",
                    "Critical Element 3 intrínseco. Decos: Critical III [3] + Critical II [2] (Crit Boost 5). Qualquer LS boa com elemento serve.", 2)
                .Add(SEC_ARM, "G. Rathalos Helm β — WEX 1 · Scorcher", "Decos: Mighty [2] ×2.", 1)
                .Add(SEC_ARM, "Gore Mail α — Antivirus 1 (peça Gore)", "Decos: livres por enquanto.", 1)
                .Add(SEC_ARM, "G. Arkveld Vambraces β — WEX 2", "Decos: Sheath [1] ×3 (Quick Sheathe 3 — prioridade alta).", 2)
                .Add(SEC_ARM, "G. Rathalos Coil β — Scorcher", "Decos: Mighty [2] + Sane [1] + Steadfast [1].", 1)
                .Add(SEC_ARM, "Gore Greaves β — Antivirus 1", "Decos: Steadfast [1] ×2. Fecha Black Eclipse + Antivirus 3.", 1)
                .Add(SEC_TAL, "Exploiter Charm II (Hunter Symbol III, HR41)",
                    "Sem decos de Sheath ainda, usa Sheathe Charm II e aceita WEX 3. Mantle: Corrupted.", 1));

            Builds.Add(new BuildDef("gs_hr40", "Espadão", "◆", "Progressão HR40 — carrega até o HR100",
                "High Lagia Blade · Agitator 5 · Focus 3 · Crit Boost 5 · Counterstrike 3 · Black Eclipse")
                { MinHR = 40 }
                .Add(SEC_ARMA, "High Lagia Blade (Lagiacrus, trovão 550)",
                    "Focus 2 intrínseco. Decos: Critical III [3] + Critical II [2] (Crit Boost 5) + Focus [1] (Focus 3).", 2)
                .Add(SEC_ARM, "G. Fulgur Helm β — Agitator 2 · Second Wind", "Decos: Counter [2].", 1)
                .Add(SEC_ARM, "Arkvulcan Mail β — WEX 1", "Decos: Tenderizer [3] + Counter [2].", 1)
                .Add(SEC_ARM, "G. Fulgur Vambraces β — Maximum Might 1", "Decos: Mighty [2] ×2.", 1)
                .Add(SEC_ARM, "Gore Coil β — Constitution 2 (peça Gore)", "Decos: Challenger [3] + Counter [2].", 1)
                .Add(SEC_ARM, "Gore Greaves β — Antivirus 1", "Decos: Chain [3] + Sane [1] ×2 (Antivirus 3).", 2)
                .Add(SEC_TAL, "Challenger Charm II (Agitator 2 craftável)", "Fecha Agitator 5 com o Challenger da cintura. Mantle: Corrupted.", 1));
        }

        public static List<string> Weapons()
        {
            List<string> list = new List<string>();
            foreach (BuildDef b in Builds) if (!list.Contains(b.Weapon)) list.Add(b.Weapon);
            return list;
        }
        public static List<BuildDef> OfWeapon(string w)
        {
            List<BuildDef> list = new List<BuildDef>();
            foreach (BuildDef b in Builds) if (b.Weapon == w) list.Add(b);
            return list;
        }
    }

    public class MainForm : Form
    {
        public const string CurrentVersion = "1.4.0";
        static readonly Color BG = Color.FromArgb(18, 21, 28);
        static readonly Color PanelBg = Color.FromArgb(23, 27, 36);
        static readonly Color CardBg = Color.FromArgb(32, 38, 52);
        static readonly Color CardChecked = Color.FromArgb(26, 34, 30);
        static readonly Color Gold = Color.FromArgb(232, 179, 61);
        static readonly Color GoldDark = Color.FromArgb(146, 108, 32);
        static readonly Color Txt = Color.FromArgb(232, 236, 243);
        static readonly Color Muted = Color.FromArgb(154, 163, 178);
        static readonly Color Green = Color.FromArgb(76, 195, 138);
        static readonly Color Cyan = Color.FromArgb(91, 192, 235);

        AppConfig cfg = new AppConfig();
        string cfgPath = "";
        bool rebuilding = false;
        BuildDef currentBuild = null;

        Panel sidebar;
        Dictionary<string, Button> weaponButtons = new Dictionary<string, Button>();
        Label titleLabel, summaryLabel, percentLabel, statusLabel, verLabel;
        ComboBox buildCombo;
        TextBox searchBox;
        CheckBox chkPending, chkOptional;
        Panel scrollPanel, progressFill, progPanel;
        string detectedGameFolder = "";
        string detectedSaveFolder = "";
        NumericUpDown hrInput;
        CheckBox chkMyHr;
        Label recLabel;
        ToolTip tt;
        Label gameStatusLabel;
        CheckBox chkWatch;
        System.Windows.Forms.Timer tmMonitor;
        DateTime lastSaveWrite = DateTime.MinValue;
        DateTime lastExportWrite = DateTime.MinValue;
        FlowLayoutPanel flowPanel;
        Label emptyLabel;

        public MainForm()
        {
            Text = "MH Wilds · Farm Check";
            BackColor = BG;
            ForeColor = Txt;
            Font = new Font("Segoe UI", 9.5f);
            MinimumSize = new Size(980, 580);
            Size = new Size(1060, 680);
            StartPosition = FormStartPosition.CenterScreen;

            LoadConfig();
            tt = new ToolTip();
            tt.AutoPopDelay = 6000;
            tt.InitialDelay = 400;
            tt.ReshowDelay = 100;

            // Header
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 58;
            header.BackColor = Color.FromArgb(24, 28, 38);
            header.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Gold, 2f)) e.Graphics.DrawLine(p, 0, 57, header.Width, 57);
            };
            Label h1 = new Label();
            h1.Text = "MONSTER HUNTER WILDS  ·  FARM CHECK";
            h1.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            h1.ForeColor = Gold;
            h1.AutoSize = true;
            h1.Location = new Point(16, 7);
            header.Controls.Add(h1);
            Label h2 = new Label();
            h2.Text = "Escolha a arma → escolha a build → marque o que já farmou. O progresso salva sozinho.";
            h2.Font = new Font("Segoe UI", 8.5f);
            h2.ForeColor = Muted;
            h2.AutoSize = true;
            h2.Location = new Point(17, 32);
            header.Controls.Add(h2);
            verLabel = new Label();
            verLabel.Text = "v" + CurrentVersion;
            verLabel.ForeColor = Muted;
            verLabel.AutoSize = true;
            verLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            verLabel.Location = new Point(Width - 90, 10);
            header.Controls.Add(verLabel);
            Button hdrUpdate = new Button();
            hdrUpdate.Text = "ATUALIZAR APP";
            hdrUpdate.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            hdrUpdate.BackColor = Gold;
            hdrUpdate.ForeColor = Color.FromArgb(20, 18, 10);
            hdrUpdate.FlatStyle = FlatStyle.Flat;
            hdrUpdate.FlatAppearance.BorderSize = 0;
            hdrUpdate.Size = new Size(128, 30);
            hdrUpdate.Location = new Point(700, 14);
            hdrUpdate.Click += delegate { CheckForUpdate(true); };
            header.Controls.Add(hdrUpdate);
            tt.SetToolTip(hdrUpdate, "Verifica se há uma versão nova no GitHub e atualiza o app sozinho (com conferência SHA256).");
            header.Resize += delegate { verLabel.Left = header.Width - 70; hdrUpdate.Left = header.Width - 206; };
            // (docking: os painéis são adicionados ao form no fim do construtor, na ordem certa)

            // Sidebar
            sidebar = new Panel();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 198;
            sidebar.BackColor = PanelBg;
            sidebar.AutoScroll = true;
            Label hrTitle = new Label();
            hrTitle.Text = "SEU HR (Hunter Rank)";
            hrTitle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            hrTitle.ForeColor = Gold;
            hrTitle.Location = new Point(14, 12);
            hrTitle.AutoSize = true;
            sidebar.Controls.Add(hrTitle);
            hrInput = new NumericUpDown();
            hrInput.Location = new Point(14, 34);
            hrInput.Size = new Size(82, 26);
            hrInput.Minimum = 0;
            hrInput.Maximum = 999;
            hrInput.BackColor = CardBg;
            hrInput.ForeColor = Txt;
            hrInput.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            hrInput.BorderStyle = BorderStyle.FixedSingle;
            hrInput.Value = Math.Min(999, Math.Max(0, cfg.HunterRank));
            sidebar.Controls.Add(hrInput);
            tt.SetToolTip(hrInput, "Seu Hunter Rank (HR). Fica no menu do caçador dentro do jogo. Com ele, o app recomenda a melhor build da arma pro seu rank.");
            Label hrHint = new Label();
            hrHint.Text = "0 = sem HR";
            hrHint.ForeColor = Muted;
            hrHint.Font = new Font("Segoe UI", 8f);
            hrHint.Location = new Point(102, 39);
            hrHint.Size = new Size(92, 18);
            sidebar.Controls.Add(hrHint);
            chkMyHr = new CheckBox();
            chkMyHr.Text = "Só builds do meu HR";
            chkMyHr.ForeColor = Txt;
            chkMyHr.AutoSize = true;
            chkMyHr.Location = new Point(14, 64);
            chkMyHr.CheckedChanged += delegate { RefreshBuildCombo(true); };
            sidebar.Controls.Add(chkMyHr);
            tt.SetToolTip(chkMyHr, "Esconde as builds que pedem um HR maior que o seu. Desmarque pra ver o objetivo final.");
            hrInput.ValueChanged += delegate
            {
                cfg.HunterRank = (int)hrInput.Value;
                SaveConfig();
                RefreshBuildCombo(true);
            };

            gameStatusLabel = new Label();
            gameStatusLabel.Text = "○ Jogo: verificando...";
            gameStatusLabel.ForeColor = Muted;
            gameStatusLabel.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            gameStatusLabel.Location = new Point(14, 86);
            gameStatusLabel.Size = new Size(178, 18);
            gameStatusLabel.AutoEllipsis = true;
            sidebar.Controls.Add(gameStatusLabel);
            tt.SetToolTip(gameStatusLabel, "Detecta automaticamente se o Monster Hunter Wilds está aberto e quando o save é atualizado. Abrir o jogo não é necessário pra detectar a instalação.");
            chkWatch = new CheckBox();
            chkWatch.Text = "Monitorar jogo/save";
            chkWatch.ForeColor = Txt;
            chkWatch.AutoSize = true;
            chkWatch.Location = new Point(14, 104);
            chkWatch.Checked = cfg.AutoWatch;
            chkWatch.CheckedChanged += delegate
            {
                cfg.AutoWatch = chkWatch.Checked;
                SaveConfig();
                if (chkWatch.Checked) { if (tmMonitor != null) tmMonitor.Start(); MonitorTick(); }
                else if (tmMonitor != null) { tmMonitor.Stop(); gameStatusLabel.Text = "○ Monitoramento desligado"; gameStatusLabel.ForeColor = Muted; }
            };
            sidebar.Controls.Add(chkWatch);
            tt.SetToolTip(chkWatch, "Vigia o processo do jogo, o save e o arquivo de inventário exportado. Mudanças no export em texto (JSON/TXT) são importadas sozinhas.");

            Label sideTitle = new Label();
            sideTitle.Text = "ARMAS";
            sideTitle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            sideTitle.ForeColor = Gold;
            sideTitle.Location = new Point(14, 128);
            sideTitle.AutoSize = true;
            sidebar.Controls.Add(sideTitle);

            int y = 152;
            foreach (string w in Data.Weapons())
            {
                Button b = new Button();
                b.Text = "◆  " + w;
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.Tag = w;
                b.Location = new Point(10, y);
                b.Size = new Size(178, 36);
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 0;
                b.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                b.Click += delegate(object s, EventArgs ev) { SelectWeapon((string)((Button)s).Tag, true); };
                sidebar.Controls.Add(b);
                weaponButtons[w] = b;
                y += 42;
            }
            sidebar.AutoScrollMinSize = new Size(0, y + 108);
            statusLabel = new Label();
            statusLabel.Text = "";
            statusLabel.ForeColor = Muted;
            statusLabel.Location = new Point(12, y + 8);
            statusLabel.Size = new Size(178, 86);
            statusLabel.Font = new Font("Segoe UI", 8f);
            sidebar.Controls.Add(statusLabel);

            // Main area
            Panel main = new Panel();
            main.Dock = DockStyle.Fill;
            main.BackColor = BG;

            titleLabel = new Label();
            titleLabel.Font = new Font("Segoe UI", 17f, FontStyle.Bold);
            titleLabel.ForeColor = Txt;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(18, 10);
            main.Controls.Add(titleLabel);

            buildCombo = new ComboBox();
            buildCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            buildCombo.Location = new Point(18, 48);
            buildCombo.Size = new Size(470, 26);
            buildCombo.Font = new Font("Segoe UI", 10f);
            buildCombo.BackColor = CardBg;
            buildCombo.ForeColor = Txt;
            buildCombo.FlatStyle = FlatStyle.Flat;
            buildCombo.SelectedIndexChanged += delegate { SelectBuild((BuildDef)buildCombo.SelectedItem); };
            main.Controls.Add(buildCombo);
            tt.SetToolTip(buildCombo, "Builds da arma ordenadas por HR mínimo ([HR41+], [HR100+]...). A faixa dourada recomenda a ideal pro seu HR.");

            // Progress (top right)
            progPanel = new Panel();
            progPanel.Location = new Point(main.Width - 250, 12);
            progPanel.Size = new Size(220, 62);
            progPanel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            main.Controls.Add(progPanel);
            percentLabel = new Label();
            percentLabel.Text = "0%";
            percentLabel.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
            percentLabel.ForeColor = Gold;
            percentLabel.AutoSize = true;
            percentLabel.Location = new Point(0, 0);
            progPanel.Controls.Add(percentLabel);
            Label progCaption = new Label();
            progCaption.Text = "da build farmado";
            progCaption.ForeColor = Muted;
            progCaption.Font = new Font("Segoe UI", 8.5f);
            progCaption.AutoSize = true;
            progCaption.Location = new Point(2, 36);
            progPanel.Controls.Add(progCaption);
            Panel progBg = new Panel();
            progBg.BackColor = Color.FromArgb(42, 48, 62);
            progBg.Location = new Point(0, 54);
            progBg.Size = new Size(210, 9);
            progPanel.Controls.Add(progBg);
            progressFill = new Panel();
            progressFill.BackColor = Green;
            progressFill.Location = new Point(0, 0);
            progressFill.Size = new Size(0, 9);
            progBg.Controls.Add(progressFill);
            progPanel.Tag = progBg;

            summaryLabel = new Label();
            summaryLabel.ForeColor = Cyan;
            summaryLabel.Font = new Font("Segoe UI", 9f);
            summaryLabel.Location = new Point(18, 80);
            summaryLabel.Size = new Size(640, 28);
            summaryLabel.MaximumSize = new Size(640, 28);
            main.Controls.Add(summaryLabel);

            recLabel = new Label();
            recLabel.Text = "Informe seu HR na esquerda — eu recomendo a build certa pro seu rank.";
            recLabel.ForeColor = Muted;
            recLabel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            recLabel.BackColor = PanelBg;
            recLabel.Location = new Point(18, 110);
            recLabel.Size = new Size(640, 26);
            recLabel.MaximumSize = new Size(640, 26);
            recLabel.AutoEllipsis = true;
            recLabel.TextAlign = ContentAlignment.MiddleLeft;
            main.Controls.Add(recLabel);

            // Filter row
            Panel filterRow = new Panel();
            filterRow.Location = new Point(18, 142);
            filterRow.Size = new Size(700, 30);
            filterRow.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            main.Controls.Add(filterRow);
            Label searchLbl = new Label();
            searchLbl.Text = "Buscar item:";
            searchLbl.ForeColor = Muted;
            searchLbl.AutoSize = true;
            searchLbl.Location = new Point(0, 5);
            filterRow.Controls.Add(searchLbl);
            searchBox = new TextBox();
            searchBox.Location = new Point(86, 2);
            searchBox.Size = new Size(240, 24);
            searchBox.BackColor = CardBg;
            searchBox.ForeColor = Txt;
            searchBox.BorderStyle = BorderStyle.FixedSingle;
            searchBox.TextChanged += delegate { RebuildList(); };
            filterRow.Controls.Add(searchBox);
            tt.SetToolTip(searchBox, "Busca rápida nos itens (atalho Ctrl+F).");
            chkPending = new CheckBox();
            chkPending.Text = "Só pendentes";
            chkPending.ForeColor = Txt;
            chkPending.Location = new Point(340, 3);
            chkPending.AutoSize = true;
            chkPending.CheckedChanged += delegate { RebuildList(); };
            filterRow.Controls.Add(chkPending);
            chkOptional = new CheckBox();
            chkOptional.Text = "Mostrar opcionais";
            chkOptional.ForeColor = Txt;
            chkOptional.Location = new Point(470, 3);
            chkOptional.AutoSize = true;
            chkOptional.Checked = true;
            chkOptional.CheckedChanged += delegate { RebuildList(); };
            filterRow.Controls.Add(chkOptional);

            // Checklist scroll
            scrollPanel = new Panel();
            scrollPanel.Location = new Point(18, 174);
            scrollPanel.Size = new Size(700, 400);
            scrollPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            scrollPanel.BackColor = BG;
            scrollPanel.AutoScroll = true;
            main.Controls.Add(scrollPanel);
            flowPanel = new FlowLayoutPanel();
            flowPanel.FlowDirection = FlowDirection.TopDown;
            flowPanel.WrapContents = false;
            flowPanel.BackColor = BG;
            flowPanel.AutoScroll = false;
            scrollPanel.Controls.Add(flowPanel);
            scrollPanel.Resize += delegate { flowPanel.Width = scrollPanel.ClientSize.Width - 26; RebuildList(false); };

            emptyLabel = new Label();
            emptyLabel.Text = "Nada por aqui com esses filtros.";
            emptyLabel.ForeColor = Muted;
            emptyLabel.AutoSize = true;
            emptyLabel.Visible = false;
            flowPanel.Controls.Add(emptyLabel);

            // Footer buttons (2 linhas)
            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 80;
            footer.BackColor = PanelBg;
            AddFooterButton(footer, "Detectar meu jogo", 14, 7, delegate { DetectGame(); });
            AddFooterButton(footer, "Importar inventário exportado", 168, 7, delegate { ImportInventory(); });
            AddFooterButton(footer, "Atualizar app", 410, 7, delegate { CheckForUpdate(true); });
            AddFooterButton(footer, "URL de atualização…", 536, 7, delegate { ShowSettings(); });
            AddFooterButton(footer, "Próximo farm", 719, 7, delegate { GotoNextFarm(); });
            AddFooterButton(footer, "Exportar checklist (.txt)", 14, 43, delegate { ExportTxt(); });
            AddFooterButton(footer, "Importar progresso", 219, 43, delegate { ImportProgress(); });
            AddFooterButton(footer, "Resetar build atual", 377, 43, delegate { ResetBuild(); });
            Button about = new Button();
            about.Text = "Como funciona";
            about.Location = new Point(806, 43);
            about.Size = new Size(120, 32);
            about.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            about.FlatStyle = FlatStyle.Flat;
            about.FlatAppearance.BorderColor = Color.FromArgb(60, 66, 82);
            about.BackColor = CardBg;
            about.ForeColor = Txt;
            about.Click += delegate { ShowAbout(); };
            footer.Controls.Add(about);
            footer.Resize += delegate { about.Left = Math.Max(820, footer.ClientSize.Width - 134); };

            // Ordem de docking do WinForms: quem entra por último tem prioridade.
            // Fill PRIMEIRO, depois Left/Bottom e Top por último -> nada se sobrepõe.
            Controls.Add(main);
            Controls.Add(sidebar);
            Controls.Add(footer);
            Controls.Add(header);

            // Mantém o bloco de progresso colado no canto direito ao redimensionar
            EventHandler layoutTop = delegate
            {
                if (progPanel != null && main.ClientSize.Width > 300)
                {
                    progPanel.Left = main.ClientSize.Width - 242;
                    if (summaryLabel != null) summaryLabel.Width = Math.Max(300, progPanel.Left - 40);
                    if (recLabel != null && summaryLabel != null) recLabel.Width = summaryLabel.Width;
                    // Larguras manuais: painéis criados em código não têm o tamanho "de design" esperado pelo Anchor
                    if (scrollPanel != null) scrollPanel.Width = Math.Max(420, main.ClientSize.Width - 36);
                    if (filterRow != null) filterRow.Width = Math.Max(420, main.ClientSize.Width - 36);
                }
            };
            main.Resize += layoutTop;
            this.Resize += delegate { layoutTop(this, EventArgs.Empty); };

            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Control && e.KeyCode == Keys.F) { searchBox.Focus(); searchBox.SelectAll(); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.E) { ExportTxt(); e.Handled = true; }
            };

            // Initial selection
            string startWeapon = cfg.Weapon;
            if (string.IsNullOrEmpty(startWeapon) || !Data.Weapons().Contains(startWeapon)) startWeapon = "Transmachado";
            SelectWeapon(startWeapon, false);
            if (!string.IsNullOrEmpty(cfg.BuildId))
            {
                foreach (BuildDef b in Data.OfWeapon(startWeapon)) if (b.Id == cfg.BuildId) { buildCombo.SelectedItem = b; break; }
            }
            if (currentBuild == null && buildCombo.Items.Count > 0) buildCombo.SelectedIndex = 0;

            try { ScanGameText(); } catch { }
            tmMonitor = new System.Windows.Forms.Timer();
            tmMonitor.Interval = 3000;
            tmMonitor.Tick += delegate { MonitorTick(); };
            MonitorTick();
            if (cfg.AutoWatch) tmMonitor.Start();

            if (cfg.AutoCheck && !string.IsNullOrEmpty(cfg.UpdateUrl))
            {
                Thread t = new Thread(delegate() { CheckForUpdate(false); });
                t.IsBackground = true;
                t.Start();
            }
        }

        void AddFooterButton(Panel footer, string text, int x, EventHandler onClick) { AddFooterButton(footer, text, x, 7, onClick); }
        void AddFooterButton(Panel footer, string text, int x, int y, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(Math.Max(118, text.Length * 7 + 26), 32);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(60, 66, 82);
            b.BackColor = CardBg;
            b.ForeColor = Txt;
            b.Click += onClick;
            if (tt != null)
            {
                string tip = text;
                if (text.IndexOf("Detectar") >= 0) tip = "Acha a instalação do Monster Hunter Wilds na Steam e o arquivo de save neste PC (só leitura).";
                else if (text.IndexOf("Importar inventário") >= 0) tip = "Lê o JSON exportado dentro do jogo (ex.: Monster Hunter Armory Exporter) e marca os itens que você já tem.";
                else if (text.IndexOf("Atualizar app") >= 0) tip = "Verifica se há versão nova no GitHub e atualiza o app sozinho.";
                else if (text.IndexOf("URL de atualização") >= 0) tip = "Onde colar o endereço do manifest.json de auto-update (GitHub).";
                else if (text.IndexOf("Próximo farm") >= 0) tip = "Rola a checklist até o próximo item de prioridade ALTA que falta.";
                else if (text.IndexOf("Exportar checklist") >= 0) tip = "Salva um .txt com a checklist e os checks (atalho Ctrl+E).";
                else if (text.IndexOf("Importar progresso") >= 0) tip = "Importa os checks de um farmcheck_config.json (ex.: outro PC).";
                else if (text.IndexOf("Resetar") >= 0) tip = "Desmarca todos os itens da build atual.";
                tt.SetToolTip(b, tip);
            }
            footer.Controls.Add(b);
        }

        // ---------- selection ----------
        void SelectWeapon(string weapon, bool save)
        {
            cfg.Weapon = weapon;
            foreach (KeyValuePair<string, Button> kv in weaponButtons)
            {
                bool sel = kv.Key == weapon;
                kv.Value.BackColor = sel ? CardBg : PanelBg;
                kv.Value.ForeColor = sel ? Gold : Txt;
                kv.Value.FlatAppearance.BorderSize = sel ? 1 : 0;
                if (sel) kv.Value.FlatAppearance.BorderColor = GoldDark;
            }
            titleLabel.Text = weapon;
            RefreshBuildCombo(false);
            if (save) SaveConfig();
        }

        BuildDef RecommendedBuild(string weapon)
        {
            List<BuildDef> all = Data.OfWeapon(weapon);
            if (all.Count == 0) return null;
            if (cfg.HunterRank <= 0) return all[0];
            BuildDef best = null;
            BuildDef next = null;
            foreach (BuildDef b in all)
            {
                if (b.MinHR <= cfg.HunterRank && (best == null || b.MinHR > best.MinHR)) best = b;
                if (next == null || b.MinHR < next.MinHR) next = b;
            }
            return best != null ? best : next;
        }

        void RefreshBuildCombo(bool keepSelection)
        {
            if (string.IsNullOrEmpty(cfg.Weapon) || buildCombo == null) return;
            BuildDef prev = currentBuild;
            bool myHrOnly = chkMyHr != null && chkMyHr.Checked;
            rebuilding = true;
            buildCombo.Items.Clear();
            List<BuildDef> filtered = Data.OfWeapon(cfg.Weapon)
                .Where(b => !myHrOnly || cfg.HunterRank == 0 || b.MinHR <= cfg.HunterRank)
                .OrderBy(b => b.MinHR)
                .ToList();
            foreach (BuildDef b in filtered) buildCombo.Items.Add(b);
            rebuilding = false;
            BuildDef chosen = null;
            if (keepSelection && prev != null && filtered.Contains(prev)) chosen = prev;
            else if (cfg.HunterRank > 0 && filtered.Count > 0)
            {
                BuildDef rec = RecommendedBuild(cfg.Weapon);
                if (rec != null && filtered.Contains(rec)) chosen = rec;
            }
            if (chosen == null && filtered.Count > 0) chosen = filtered[0];
            if (chosen != null) buildCombo.SelectedItem = chosen;
            else
            {
                currentBuild = null;
                summaryLabel.Text = "";
                RebuildList(true);
            }
            UpdateRecommendation();
        }

        void UpdateRecommendation()
        {
            if (recLabel == null) return;
            if (cfg.HunterRank <= 0)
            {
                recLabel.Text = "Informe seu HR na esquerda — eu recomendo a build certa pro seu rank.";
                recLabel.ForeColor = Muted;
                return;
            }
            BuildDef rec = RecommendedBuild(cfg.Weapon);
            int available = 0;
            foreach (BuildDef b in Data.OfWeapon(cfg.Weapon)) if (b.MinHR <= cfg.HunterRank) available++;
            string text;
            bool locked = currentBuild != null && currentBuild.MinHR > cfg.HunterRank;
            if (rec != null && rec.MinHR <= cfg.HunterRank)
                text = "★ Recomendado pro HR" + cfg.HunterRank + ": " + rec.Name + " (HR" + rec.MinHR + "+) · " + available + " build(s) liberada(s).";
            else if (rec != null)
                text = "Nenhuma build liberada no HR" + cfg.HunterRank + " ainda. Próxima: " + rec.Name + " (HR" + rec.MinHR + "+).";
            else
                text = "Sem builds cadastradas para esta arma.";
            if (locked)
                text += "  Atenção: a build atual pede HR" + currentBuild.MinHR + " (faltam " + (currentBuild.MinHR - cfg.HunterRank) + ").";
            recLabel.Text = text;
            recLabel.ForeColor = locked ? Color.FromArgb(255, 150, 90) : Gold;
        }

        void SelectBuild(BuildDef b)
        {
            if (b == null) return;
            currentBuild = b;
            cfg.BuildId = b.Id;
            cfg.Weapon = b.Weapon;
            summaryLabel.Text = b.Summary;
            RebuildList(true);
            UpdateRecommendation();
            SaveConfig();
        }

        string ItemId(int index) { return currentBuild.Id + ":" + index; }

        // ---------- checklist UI ----------
        void RebuildList() { RebuildList(true); }
        void RebuildList(bool updateProgress)
        {
            if (currentBuild == null || flowPanel == null) return;
            rebuilding = true;
            flowPanel.Controls.Clear();
            int width = Math.Max(420, scrollPanel.ClientSize.Width - 30);
            string q = (searchBox.Text ?? "").Trim().ToLower();
            string lastSection = "";
            Dictionary<string, int> secTotal = new Dictionary<string, int>();
            Dictionary<string, int> secDone = new Dictionary<string, int>();
            for (int j = 0; j < currentBuild.Items.Count; j++)
            {
                string sn = currentBuild.Items[j].Section;
                secTotal[sn] = (secTotal.ContainsKey(sn) ? secTotal[sn] : 0) + 1;
                if (cfg.Checked.ContainsKey(currentBuild.Id + ":" + j) && cfg.Checked[currentBuild.Id + ":" + j])
                    secDone[sn] = (secDone.ContainsKey(sn) ? secDone[sn] : 0) + 1;
            }
            int shown = 0;
            for (int i = 0; i < currentBuild.Items.Count; i++)
            {
                FarmItem item = currentBuild.Items[i];
                if (!chkOptional.Checked && item.Priority == 0) continue;
                bool isChecked = cfg.Checked.ContainsKey(ItemId(i)) && cfg.Checked[ItemId(i)];
                if (chkPending.Checked && isChecked) continue;
                if (q.Length > 0 && (item.Name + " " + item.Detail).ToLower().IndexOf(q) < 0) continue;

                if (item.Section != lastSection)
                {
                    lastSection = item.Section;
                    Label sec = new Label();
                    int dsec = secDone.ContainsKey(item.Section) ? secDone[item.Section] : 0;
                    sec.Text = item.Section + "   (" + dsec + "/" + secTotal[item.Section] + ")";
                    sec.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                    sec.ForeColor = Gold;
                    sec.AutoSize = false;
                    sec.Size = new Size(width, 26);
                    sec.Margin = new Padding(0, 10, 0, 4);
                    flowPanel.Controls.Add(sec);
                }
                flowPanel.Controls.Add(MakeRow(item, i, isChecked, width));
                shown++;
            }
            if (shown == 0)
            {
                Label empty = new Label();
                empty.Text = "Nada por aqui com esses filtros. Limpa a busca ou desmarca \"Só pendentes\".";
                empty.ForeColor = Muted;
                empty.AutoSize = false;
                empty.Size = new Size(width, 28);
                flowPanel.Controls.Add(empty);
            }
            flowPanel.Height = 0;
            foreach (Control c in flowPanel.Controls) flowPanel.Height += c.Height + c.Margin.Vertical;
            flowPanel.Height += 16;
            rebuilding = false;
            if (updateProgress) UpdateProgress();
        }

        MonsterInfo MonsterFor(FarmItem item)
        {
            string s = (item.Name + " " + item.Detail).ToLower();
            Func<string, bool> has = delegate(string k) { return s.IndexOf(k) >= 0; };
            bool gamma = item.Name.IndexOf('γ') >= 0;
            if (has("insurrection") || has("seregios")) return new MonsterInfo("Seregios (temperado)", "seregios");
            if (has("immolator") || has("nerscylla")) return new MonsterInfo("Nerscylla", "nerscylla");
            if (has("sororal")) return new MonsterInfo("Arkveld Arquitemperado (side quest Nadia)", "sororal");
            if (has("g. arkveld")) return new MonsterInfo("Guardian Arkveld", "arkveld_g");
            if (has("arkvulcan") || has("arkveld")) return new MonsterInfo(gamma ? "Arkveld Arquitemperado" : "Arkveld", "arkveld");
            if (has("gogmazios") || has("gogma")) return new MonsterInfo("Gogmazios", "gogma");
            if (has("udra")) return gamma ? new MonsterInfo("Nu Udra Arquitemperado", "udra_g") : new MonsterInfo("Nu Udra", "udra_b");
            if (has("dahaad")) return new MonsterInfo(gamma ? "Jin Dahaad Arquitemperado" : "Jin Dahaad", "dahaad");
            if (has("duna")) return new MonsterInfo(gamma ? "Uth Duna Arquitemperado" : "Uth Duna", "duna");
            if (has("lagiacrus") || has("lagia")) return new MonsterInfo("Lagiacrus", "lagi");
            if (has("ebony")) return new MonsterInfo("Guardian Ebony Odogaron", "ebony");
            if (has("fulgur")) return new MonsterInfo("Guardian Fulgur Anjanath", "fulgur");
            if (has("mizutsune")) return new MonsterInfo("Mizutsune", "mizutsune");
            if (has("g. rathalos")) return new MonsterInfo("Guardian Rathalos", "rathalos_g");
            if (has("rathalos")) return new MonsterInfo("Rathalos", "rathalos");
            if (has("rathian")) return new MonsterInfo("Rathian", "");
            if (has("gore")) return new MonsterInfo("Gore Magala", item.Name.IndexOf('α') >= 0 ? "gore_alpha" : "gore_beta");
            if (has("artian")) return new MonsterInfo("Gogmazios (upgrade) + Investigações temperadas", "artian");
            return new MonsterInfo("Investigações temperadas (rank alto)", "");
        }

        Dictionary<string, Image> imgCache = new Dictionary<string, Image>();
        Image GetItemImage(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (imgCache.ContainsKey(key)) return imgCache[key];
            Image found = null;
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                string rn = null;
                foreach (string n in asm.GetManifestResourceNames())
                {
                    if (n.EndsWith("." + key + ".png")) { rn = n; break; }
                }
                if (rn != null)
                {
                    using (Stream ms = asm.GetManifestResourceStream(rn))
                    {
                        if (ms != null) { using (Image tmp = Image.FromStream(ms)) found = new Bitmap(tmp); }
                    }
                }
            }
            catch { }
            imgCache[key] = found;
            return found;
        }

        void GotoNextFarm()
        {
            if (currentBuild == null) return;
            int found = -1;
            for (int i = 0; i < currentBuild.Items.Count; i++)
            {
                if (currentBuild.Items[i].Priority == 2 && !(cfg.Checked.ContainsKey(ItemId(i)) && cfg.Checked[ItemId(i)])) { found = i; break; }
            }
            if (found < 0) { statusLabel.Text = "Nenhum item ALTA pendente nesta build."; return; }
            FarmItem item = currentBuild.Items[found];
            string hint = "Próximo farm: " + item.Name + " (" + MonsterFor(item).Name + ")";
            bool shown = false;
            foreach (Control c in flowPanel.Controls)
            {
                Panel row = c as Panel;
                if (row != null && row.Tag is int && (int)row.Tag == found)
                {
                    shown = true;
                    scrollPanel.AutoScrollPosition = new Point(0, -(row.Location.Y - 8));
                    row.BackColor = Color.FromArgb(58, 48, 20);
                    System.Windows.Forms.Timer t = null;
                    t = new System.Windows.Forms.Timer();
                    t.Interval = 1600;
                    t.Tick += delegate { row.BackColor = CardBg; t.Stop(); t.Dispose(); };
                    t.Start();
                    break;
                }
            }
            statusLabel.Text = hint + (shown ? "" : " (limpe os filtros pra ver)");
        }

        Panel MakeRow(FarmItem item, int index, bool isChecked, int width)
        {
            Panel row = new Panel();
            MonsterInfo mi = MonsterFor(item);
            Image thumbSrc = GetItemImage(mi.Key);
            bool hasImg = thumbSrc != null;
            string displayDetail = (mi.Name.Length > 0 ? "Alvo: " + mi.Name + " · " : "") + item.Detail;
            int contentX = hasImg ? 96 : 44;
            int textW = width - 170 - (hasImg ? 48 : 0);
            if (textW < 160) textW = 160;
            int charsPerLine = Math.Max(40, textW / 9);
            int lines = (int)Math.Ceiling((double)displayDetail.Length / charsPerLine);
            if (lines < 2) lines = 2;
            if (lines > 5) lines = 5;
            int rowHeight = 26 + lines * 13 + 12;
            if (hasImg && rowHeight < 68) rowHeight = 68;
            row.Size = new Size(width, rowHeight);
            row.Margin = new Padding(0, 0, 0, 6);
            row.BackColor = isChecked ? CardChecked : CardBg;
            row.Tag = index;

            CheckBox chk = new CheckBox();
            chk.Location = new Point(hasImg ? 64 : 12, 20);
            chk.Size = new Size(24, 24);
            chk.Checked = isChecked;
            chk.Tag = index;
            chk.CheckedChanged += delegate(object s, EventArgs e)
            {
                if (rebuilding) return;
                int idx = (int)((CheckBox)s).Tag;
                cfg.Checked[ItemId(idx)] = ((CheckBox)s).Checked;
                SaveConfig();
                RebuildList(false);
                UpdateProgress();
            };
            row.Controls.Add(chk);

            PictureBox pb = null;
            if (hasImg)
            {
                pb = new PictureBox();
                pb.Image = new Bitmap(thumbSrc);
                pb.SizeMode = PictureBoxSizeMode.StretchImage;
                pb.Location = new Point(10, 10);
                pb.Size = new Size(48, 48);
                row.Controls.Add(pb);
            }

            Label name = new Label();
            name.Text = item.Name;
            name.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            name.ForeColor = isChecked ? Muted : Txt;
            name.Location = new Point(contentX, 6);
            name.Size = new Size(textW, 20);
            name.AutoEllipsis = true;
            row.Controls.Add(name);

            Label detail = new Label();
            detail.Text = displayDetail;
            detail.Font = new Font("Segoe UI", 8.5f);
            detail.ForeColor = Muted;
            detail.Location = new Point(contentX, 27);
            detail.Size = new Size(textW, lines * 13 + 4);
            row.Controls.Add(detail);

            Label chip = new Label();
            chip.Text = item.Priority == 2 ? "ALTA" : (item.Priority == 1 ? "MÉDIA" : "OPCIONAL");
            chip.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            chip.TextAlign = ContentAlignment.MiddleCenter;
            chip.Location = new Point(width - 112, 10);
            chip.Size = new Size(84, 22);
            chip.BackColor = item.Priority == 2 ? Gold : (item.Priority == 1 ? Color.FromArgb(58, 66, 84) : Color.FromArgb(40, 44, 54));
            chip.ForeColor = item.Priority == 2 ? Color.FromArgb(20, 18, 10) : Muted;
            row.Controls.Add(chip);

            // Click anywhere on row toggles
            EventHandler toggle = delegate { chk.Checked = !chk.Checked; };
            row.Click += toggle;
            name.Click += toggle;
            detail.Click += toggle;
            chip.Click += delegate { };
            if (pb != null) pb.Click += toggle;
            if (tt != null)
            {
                tt.SetToolTip(row, displayDetail);
                tt.SetToolTip(name, displayDetail);
                tt.SetToolTip(detail, displayDetail);
                if (pb != null) tt.SetToolTip(pb, displayDetail);
            }
            return row;
        }

        void UpdateProgress()
        {
            if (currentBuild == null) return;
            int total = 0, done = 0;
            for (int i = 0; i < currentBuild.Items.Count; i++)
            {
                total++;
                if (cfg.Checked.ContainsKey(ItemId(i)) && cfg.Checked[ItemId(i)]) done++;
            }
            int pct = total == 0 ? 0 : (int)Math.Round(done * 100.0 / total);
            percentLabel.Text = pct + "%";
            percentLabel.ForeColor = pct == 100 ? Green : Gold;
            Panel progBg = (Panel)percentLabel.Parent.Tag;
            progressFill.Width = (int)(progBg.Width * pct / 100.0);
            progressFill.Parent.Refresh();
            if (pct == 100) statusLabel.Text = "Build completa. Bora caçar!";
            else
            {
                string nextText = "";
                for (int i = 0; i < currentBuild.Items.Count; i++)
                {
                    if (currentBuild.Items[i].Priority == 2 && !(cfg.Checked.ContainsKey(ItemId(i)) && cfg.Checked[ItemId(i)]))
                    {
                        nextText = "Próximo farm: " + currentBuild.Items[i].Name + " (" + MonsterFor(currentBuild.Items[i]).Name + ")";
                        break;
                    }
                }
                statusLabel.Text = done + " de " + total + " itens marcados." + (nextText.Length > 0 ? "\n" + nextText : "");
            }
        }

        // ---------- config ----------
        string AppDirPath()
        {
            try { return Path.GetDirectoryName(Application.ExecutablePath); }
            catch { return Directory.GetCurrentDirectory(); }
        }
        string DataFilePath()
        {
            string dir = AppDirPath();
            string p = Path.Combine(dir, "farmcheck_config.json");
            try
            {
                if (!File.Exists(p))
                {
                    using (FileStream fs = new FileStream(p, FileMode.CreateNew, FileAccess.Write)) { }
                    File.Delete(p);
                }
                return p;
            }
            catch
            {
                string alt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MHWildsFarmCheck");
                Directory.CreateDirectory(alt);
                return Path.Combine(alt, "farmcheck_config.json");
            }
        }
        void LoadConfig()
        {
            cfgPath = DataFilePath();
            try
            {
                if (File.Exists(cfgPath))
                {
                    string json = File.ReadAllText(cfgPath);
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    Dictionary<string, object> d = js.Deserialize<Dictionary<string, object>>(json);
                    if (d.ContainsKey("weapon")) cfg.Weapon = Convert.ToString(d["weapon"]);
                    if (d.ContainsKey("build")) cfg.BuildId = Convert.ToString(d["build"]);
                    if (d.ContainsKey("updateUrl")) cfg.UpdateUrl = Convert.ToString(d["updateUrl"]);
                    if (d.ContainsKey("autoCheck")) cfg.AutoCheck = Convert.ToBoolean(d["autoCheck"]);
                    if (d.ContainsKey("ignoredUpdateVersion")) cfg.IgnoredUpdateVersion = Convert.ToString(d["ignoredUpdateVersion"]);
                    if (d.ContainsKey("hunterRank")) cfg.HunterRank = Convert.ToInt32(d["hunterRank"]);
                    if (d.ContainsKey("autoWatch")) cfg.AutoWatch = Convert.ToBoolean(d["autoWatch"]);
                    if (d.ContainsKey("exporterPath")) cfg.ExporterPath = Convert.ToString(d["exporterPath"]);
                    if (d.ContainsKey("checked") && d["checked"] is Dictionary<string, object>)
                    {
                        foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)d["checked"])
                            cfg.Checked[kv.Key] = Convert.ToBoolean(kv.Value);
                    }
                }
            }
            catch { }
        }
        void SaveConfig()
        {
            try
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["weapon"] = cfg.Weapon;
                d["build"] = cfg.BuildId;
                d["updateUrl"] = cfg.UpdateUrl;
                d["autoCheck"] = cfg.AutoCheck;
                d["ignoredUpdateVersion"] = cfg.IgnoredUpdateVersion;
                d["hunterRank"] = cfg.HunterRank;
                d["autoWatch"] = cfg.AutoWatch;
                d["exporterPath"] = cfg.ExporterPath;
                d["checked"] = cfg.Checked;
                JavaScriptSerializer js = new JavaScriptSerializer();
                string tmp = cfgPath + ".tmp";
                File.WriteAllText(tmp, js.Serialize(d));
                if (File.Exists(cfgPath)) File.Delete(cfgPath);
                File.Move(tmp, cfgPath);
            }
            catch { }
        }

        // ---------- actions ----------
        void ResetBuild()
        {
            if (currentBuild == null) return;
            if (MessageBox.Show("Desmarcar todos os itens desta build?", "Resetar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            List<string> keys = new List<string>();
            foreach (string k in cfg.Checked.Keys) if (k.StartsWith(currentBuild.Id + ":")) keys.Add(k);
            foreach (string k in keys) cfg.Checked.Remove(k);
            SaveConfig();
            RebuildList(true);
        }

        void ExportTxt()
        {
            if (currentBuild == null) return;
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "Texto (*.txt)|*.txt";
            dlg.FileName = currentBuild.Id + "_farm.txt";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("MH WILDS - CHECKLIST DE FARM");
            sb.AppendLine(currentBuild.Weapon + " :: " + currentBuild.Name);
            sb.AppendLine(currentBuild.Summary);
            sb.AppendLine("");
            string last = "";
            for (int i = 0; i < currentBuild.Items.Count; i++)
            {
                FarmItem item = currentBuild.Items[i];
                if (item.Section != last) { last = item.Section; sb.AppendLine("== " + last + " =="); }
                bool done = cfg.Checked.ContainsKey(ItemId(i)) && cfg.Checked[ItemId(i)];
                sb.AppendLine((done ? "[x] " : "[ ] ") + item.Name);
                sb.AppendLine("    " + item.Detail);
            }
            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("Checklist exportada:\n" + dlg.FileName, "Pronto");
        }

        void ImportProgress()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Progresso (*.json)|*.json";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                string json = File.ReadAllText(dlg.FileName);
                JavaScriptSerializer js = new JavaScriptSerializer();
                Dictionary<string, object> d = js.Deserialize<Dictionary<string, object>>(json);
                Dictionary<string, object> src = d;
                if (d.ContainsKey("checked")) src = d;
                if (src.ContainsKey("checked") && src["checked"] is Dictionary<string, object>)
                {
                    foreach (KeyValuePair<string, object> kv in (Dictionary<string, object>)src["checked"])
                        cfg.Checked[kv.Key] = Convert.ToBoolean(kv.Value);
                }
                else if (d.ContainsKey("checked"))
                {
                    // arquivo exportado direto como mapa de checks
                }
                SaveConfig();
                RebuildList(true);
                MessageBox.Show("Progresso importado.", "Pronto");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Não consegui importar esse arquivo:\n" + ex.Message, "Ops");
            }
        }

        // ---------- detecção do jogo / inventário ----------
        string NormText(string s)
        {
            if (s == null) return "";
            string decomposed = s.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            foreach (char c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLower(c));
                else sb.Append(' ');
            }
            return Regex.Replace(sb.ToString(), "\\s+", " ").Trim();
        }

        List<string> NameCandidates(string name)
        {
            List<string> raw = new List<string>();
            raw.Add(name);
            string first = name;
            int cut = name.IndexOfAny(new char[] { '—', '–', ':', '(' });
            if (cut > 3) first = name.Substring(0, cut).Trim();
            raw.Add(first);
            string[] words = name.Split(new char[] { ' ', '-', '—', '–' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2) raw.Add(words[0] + " " + words[1]);
            if (words.Length >= 3) raw.Add(words[0] + " " + words[1] + " " + words[2]);
            List<string> result = new List<string>();
            foreach (string r in raw)
            {
                string n = NormText(r);
                if (n.Length >= 7 && !result.Contains(n)) result.Add(n);
            }
            return result;
        }

        string ScanGameText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("VERIFICAÇÃO DO MONSTER HUNTER WILDS NESTE PC");
            sb.AppendLine("----------------------------------------");
            string steamPath = "";
            try { object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null); if (v != null) steamPath = Convert.ToString(v); } catch { }
            List<string> libs = new List<string>();
            if (!string.IsNullOrEmpty(steamPath))
            {
                libs.Add(steamPath);
                string vdf = Path.Combine(steamPath, "steamapps\\libraryfolders.vdf");
                try
                {
                    if (File.Exists(vdf))
                    {
                        foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                        {
                            string p = m.Groups[1].Value.Replace("\\\\", "\\");
                            if (!libs.Contains(p)) libs.Add(p);
                        }
                    }
                }
                catch { }
            }
            string gameFolder = "";
            foreach (string lib in libs)
            {
                string manifest = Path.Combine(lib, "steamapps\\appmanifest_2246340.acf");
                if (!File.Exists(manifest)) continue;
                string installDir = "MonsterHunterWilds";
                try
                {
                    Match m = Regex.Match(File.ReadAllText(manifest), "\"installdir\"\\s+\"([^\"]+)\"");
                    if (m.Success) installDir = m.Groups[1].Value;
                }
                catch { }
                string gf = Path.Combine(lib, "steamapps\\common\\" + installDir);
                if (Directory.Exists(gf)) { gameFolder = gf; break; }
            }
            if (gameFolder.Length > 0)
            {
                detectedGameFolder = gameFolder;
                bool exe = File.Exists(Path.Combine(gameFolder, "MonsterHunterWilds.exe"));
                bool reframe = Directory.Exists(Path.Combine(gameFolder, "reframework")) || File.Exists(Path.Combine(gameFolder, "dinput8.dll"));
                sb.AppendLine("[OK] Instalação encontrada:");
                sb.AppendLine("     " + gameFolder);
                sb.AppendLine("     Executável do jogo: " + (exe ? "OK" : "não achei MonsterHunterWilds.exe"));
                sb.AppendLine("     REFramework: " + (reframe ? "OK (exportador de inventário pode funcionar)" : "não encontrado"));
                // (status da sidebar é atualizado pelo monitor)
            }
            else
            {
                sb.AppendLine("[--] Instalação não localizada pelas bibliotecas da Steam.");
                sb.AppendLine("     (Se o jogo estiver em outra biblioteca, o save continua sendo procurado abaixo.)");
            }

            string saveFolder = "";
            try
            {
                string userdata = Path.Combine(steamPath, "userdata");
                if (Directory.Exists(userdata))
                {
                    foreach (string userDir in Directory.GetDirectories(userdata))
                    {
                        string candidate = Path.Combine(userDir, "2246340\\remote\\win64_save");
                        if (Directory.Exists(candidate)) { saveFolder = candidate; break; }
                    }
                }
            }
            catch { }
            sb.AppendLine("");
            if (saveFolder.Length > 0)
            {
                detectedSaveFolder = saveFolder;
                sb.AppendLine("[OK] Save encontrado:");
                sb.AppendLine("     " + saveFolder);
                foreach (string f in new string[] { "data001Slot.bin", "data00-1.bin" })
                {
                    string p = Path.Combine(saveFolder, f);
                    if (File.Exists(p))
                    {
                        FileInfo fi = new FileInfo(p);
                        sb.AppendLine("     - " + f + " (" + fi.Length + " bytes, atualizado em " + fi.LastWriteTime.ToString("dd/MM/yyyy HH:mm") + ")");
                    }
                }
                sb.AppendLine("");
                sb.AppendLine("O save é criptografado: o app NÃO lê o inventário dele direto (sem risco de corromper nada).");
                sb.AppendLine("Pra conferir o que você já tem, exporte o inventário dentro do jogo (mod REFramework —");
                sb.AppendLine("Monster Hunter Armory Inventory Exporter) e use \"Importar inventário exportado\".");
            }
            else
            {
                sb.AppendLine("[--] Save não localizado em userdata/*/2246340.");
                sb.AppendLine("     Se você joga em outra conta Steam, abra o jogo uma vez e tente de novo.");
            }
            return sb.ToString();
        }

        void DetectGame()
        {
            MessageBox.Show(ScanGameText(), "Detectar meu jogo");
        }

        string ResolveExporterPath()
        {
            try
            {
                if (!string.IsNullOrEmpty(cfg.ExporterPath) && File.Exists(cfg.ExporterPath)) return cfg.ExporterPath;
                if (!string.IsNullOrEmpty(detectedGameFolder))
                {
                    string[] candidates = new string[]
                    {
                        Path.Combine(detectedGameFolder, "reframework\\data\\MHWildsBuild_Export\\inventory.mhwb"),
                        Path.Combine(detectedGameFolder, "inventory.json"),
                        Path.Combine(detectedGameFolder, "reframework\\data\\inventory.json")
                    };
                    foreach (string c in candidates) if (File.Exists(c)) return c;
                }
            }
            catch { }
            return "";
        }

        void MonitorTick()
        {
            try
            {
                if (gameStatusLabel == null) return;
                if (!cfg.AutoWatch) { gameStatusLabel.Text = "○ Monitoramento desligado"; gameStatusLabel.ForeColor = Muted; return; }
                bool running = false;
                try { running = System.Diagnostics.Process.GetProcessesByName("MonsterHunterWilds").Length > 0; } catch { }
                string saveInfo = "save não localizado";
                bool saveChanged = false;
                if (!string.IsNullOrEmpty(detectedSaveFolder))
                {
                    string p = Path.Combine(detectedSaveFolder, "data001Slot.bin");
                    if (File.Exists(p))
                    {
                        DateTime wt = File.GetLastWriteTime(p);
                        if (lastSaveWrite == DateTime.MinValue) lastSaveWrite = wt;
                        else if (wt > lastSaveWrite) { lastSaveWrite = wt; saveChanged = true; }
                        saveInfo = "save " + lastSaveWrite.ToString("HH:mm");
                    }
                }
                string expInfo = "";
                string expPath = ResolveExporterPath();
                if (!string.IsNullOrEmpty(expPath) && File.Exists(expPath))
                {
                    DateTime wt = File.GetLastWriteTime(expPath);
                    if (lastExportWrite == DateTime.MinValue) lastExportWrite = wt;
                    else if (wt > lastExportWrite)
                    {
                        lastExportWrite = wt;
                        if (expPath.EndsWith(".json") || expPath.EndsWith(".txt"))
                        {
                            int marked = ImportInventoryFile(expPath);
                            expInfo = " · inventário: +" + marked + " itens";
                            if (marked >= 0) statusLabel.Text = "Inventário do jogo importado automaticamente: " + marked + " novo(s) item(ns) marcado(s).";
                        }
                        else expInfo = " · export atualizado";
                    }
                    else expInfo = " · export " + lastExportWrite.ToString("HH:mm");
                }
                gameStatusLabel.Text = (running ? "● Jogo aberto" : "○ Jogo fechado") + " · " + saveInfo + expInfo + (saveChanged ? " · save atualizado!" : "");
                gameStatusLabel.ForeColor = running ? Green : Muted;
                if (saveChanged) statusLabel.Text = "Save do jogo atualizado às " + lastSaveWrite.ToString("HH:mm") + ". Reexporte o inventário no jogo pra marcar itens novos.";
            }
            catch { }
        }

        int ImportInventoryFile(string path)
        {
            try
            {
                string rawText = File.ReadAllText(path);
                string normInv = NormText(rawText);
                int marked = 0;
                foreach (BuildDef b in Data.Builds)
                {
                    for (int i = 0; i < b.Items.Count; i++)
                    {
                        string key = b.Id + ":" + i;
                        if (cfg.Checked.ContainsKey(key) && cfg.Checked[key]) continue;
                        foreach (string cand in NameCandidates(b.Items[i].Name))
                        {
                            if (normInv.Contains(cand)) { cfg.Checked[key] = true; marked++; break; }
                        }
                    }
                }
                SaveConfig();
                RebuildList(false);
                return marked;
            }
            catch { return -1; }
        }

        void ImportInventory()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Inventário exportado (*.json;*.txt)|*.json;*.txt|Todos os arquivos (*.*)|*.*";
            dlg.Title = "Escolha o arquivo exportado pelo jogo (JSON/TXT com nomes)";
            if (!string.IsNullOrEmpty(detectedGameFolder) && Directory.Exists(detectedGameFolder)) dlg.InitialDirectory = detectedGameFolder;
            if (dlg.ShowDialog() != DialogResult.OK) return;
            cfg.ExporterPath = dlg.FileName;
            try { lastExportWrite = File.GetLastWriteTime(dlg.FileName); } catch { }
            SaveConfig();
            int marked = ImportInventoryFile(dlg.FileName);
            RebuildList(true);
            if (marked > 0)
                MessageBox.Show(marked + " item(ns) foram encontrados no arquivo exportado e marcados em todas as builds.\n\nEsse arquivo agora é monitorado: quando ele mudar no jogo, a importação roda sozinha.\nConfira a lista (pode haver falso positivo) e desmarque o que não for.",
                    "Importação do inventário");
            else
                MessageBox.Show("Nenhum item foi reconhecido nesse arquivo (ele foi memorizado pra monitoramento mesmo assim).\n\nO export precisa ser em TEXTO (JSON/TXT) com os NOMES das peças/decos. Arquivos criptografados (.mhwb, ex.: exportador do Monster Hunter Armory) não são legíveis pelo app.",
                    "Importação do inventário");
        }

        void ShowAbout()
        {
            string txt =
                "MH WILDS · FARM CHECK v" + CurrentVersion + "\n" +
                "================================================\n\n" +
                "COMO USAR\n" +
                "1) Informe seu HR (Hunter Rank) no campo no topo da barra lateral.\n" +
                "2) Escolha a arma na esquerda e a build no topo (ordenadas por HR mínimo).\n" +
                "3) Marque cada item conforme for farmando. A foto é do conjunto/monstro da peça, e cada item mostra o Alvo (monstro pra matar/farmar).\n" +
                "4) A faixa dourada recomenda a melhor build pro seu HR; o botão \"Próximo farm\" rola até o próximo item ALTA que falta.\n" +
                "5) Atalhos: Ctrl+F busca um item · Ctrl+E exporta a checklist (.txt).\n\n" +
                "DÚVIDAS FREQUENTES\n" +
                "• \"O que é roll Gogma?\" A arma Artian pode ser upgradada pra Gogma Artian com Gogmazios e ganha 2 rolls (1 bônus de set + 1 de grupo) mais reforços de status. No jogo: forja > upgrade Artian > reforjar. Alguns rolls específicos são listados no item da arma.\n" +
                "• \"Onde farmo deco Lv3?\" Investigações temperadas de rank alto dropam decorações; a partir do HR100, decos que não são Lv3 podem ser feitos por melding alvo no caldeirão.\n" +
                "• \"O que é talismã rolado?\" É um talismã com skills/slots sorteados. Salve um roll com as skills/slots indicadas no item — o reaproveitamento de rolls fracos costuma ser suficiente (a build indica o mínimo aceitável).\n" +
                "• \"O app lê meu save?\" Não. O save é criptografado; o app só LOCALIZA instalação e arquivos (Detectar meu jogo). Pra conferir inventário automaticamente, use \"Importar inventário exportado\" com o JSON de um exportador via REFramework (ex.: Monster Hunter Armory Exporter).\n" +
                "• \"Onde meu progresso fica salvo?\" No arquivo farmcheck_config.json ao lado do .exe. Copie a pasta inteira pra levar o progresso junto; o .zip público não inclui esse arquivo.\n" +
                "• \"Como atualizo o app?\" Botão dourado ATUALIZAR APP no topo (ou \"Atualizar app\" no rodapé). Com a URL do manifest configurada, ele baixa a versão nova do GitHub, confere o SHA256 e se atualiza sozinho.\n\n" +
                "O QUE HÁ DE NOVO\n" +
                "- v1.4.0: detecção automática ao abrir (jogo aberto/fechado, save atualizado), monitoramento do export de inventário e importação automática quando o arquivo muda.\n" +
                "- v1.3.0: fotos, monstro-alvo, Próximo farm, Atualizar no topo.\n" +
                "- Fotos dos conjuntos/peças e monstro-alvo em cada item\n" +
                "- Botão Próximo farm + contagem por seção (ex.: ARMADURA 2/5)\n" +
                "- Tooltips explicativos e esta ajuda integrada\n" +
                "- Campo de HR com recomendação automática (v1.2.0) e builds das 14 armas (v1.1.0)\n\n" +
                "Projeto: https://github.com/Offzinz/mh-wilds-farm-check\n" +
                "Projeto de fã, sem vínculo com a Capcom.";
            Form f = new Form();
            f.Text = "Como funciona · FAQ";
            f.Size = new Size(600, 520);
            f.StartPosition = FormStartPosition.CenterParent;
            f.BackColor = BG;
            f.ForeColor = Txt;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            TextBox tb = new TextBox();
            tb.Multiline = true;
            tb.ReadOnly = true;
            tb.ScrollBars = ScrollBars.Vertical;
            tb.BackColor = PanelBg;
            tb.ForeColor = Txt;
            tb.Font = new Font("Segoe UI", 9.5f);
            tb.Dock = DockStyle.Fill;
            tb.Text = txt;
            f.Controls.Add(tb);
            f.ShowDialog(this);
        }

        void ShowSettings()
        {
            Form f = new Form();
            f.Text = "URL de atualização";
            f.Size = new Size(560, 196);
            f.StartPosition = FormStartPosition.CenterParent;
            f.BackColor = BG;
            f.ForeColor = Txt;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            Label l1 = new Label();
            l1.Text = "Endereço do manifest.json de atualização (GitHub raw, por exemplo):";
            l1.Location = new Point(14, 12);
            l1.AutoSize = true;
            f.Controls.Add(l1);
            TextBox tb = new TextBox();
            tb.Text = cfg.UpdateUrl;
            tb.Location = new Point(14, 36);
            tb.Size = new Size(516, 24);
            tb.BackColor = CardBg;
            tb.ForeColor = Txt;
            f.Controls.Add(tb);
            CheckBox auto = new CheckBox();
            auto.Text = "Verificar atualizações automaticamente ao abrir";
            auto.Checked = cfg.AutoCheck;
            auto.ForeColor = Txt;
            auto.AutoSize = true;
            auto.Location = new Point(14, 70);
            f.Controls.Add(auto);
            Label l2 = new Label();
            l2.Text = "O manifest é um JSON com: version, downloadUrl (exe novo) e sha256 (opcional). Veja manifest.example.json no README.";
            l2.ForeColor = Muted;
            l2.Font = new Font("Segoe UI", 8f);
            l2.Location = new Point(14, 96);
            l2.Size = new Size(516, 30);
            f.Controls.Add(l2);
            Button save = new Button();
            save.Text = "Salvar";
            save.Location = new Point(420, 128);
            save.Size = new Size(110, 30);
            save.BackColor = Gold;
            save.ForeColor = Color.Black;
            save.FlatStyle = FlatStyle.Flat;
            save.FlatAppearance.BorderSize = 0;
            save.Click += delegate
            {
                cfg.UpdateUrl = tb.Text.Trim();
                cfg.AutoCheck = auto.Checked;
                SaveConfig();
                f.Close();
                MessageBox.Show(cfg.UpdateUrl.Length == 0 ? "URL removida." : "URL salva. Clique em \"Atualizar app\" pra verificar agora.", "Pronto");
            };
            f.Controls.Add(save);
            Button cancel = new Button();
            cancel.Text = "Cancelar";
            cancel.Location = new Point(300, 128);
            cancel.Size = new Size(110, 30);
            cancel.BackColor = CardBg;
            cancel.ForeColor = Txt;
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.Click += delegate { f.Close(); };
            f.Controls.Add(cancel);
            f.ShowDialog(this);
        }

        // ---------- auto update ----------
        Version ParseVersion(string s)
        {
            try { return new Version(s.Trim().TrimStart('v', 'V')); } catch { return new Version(0, 0, 0); }
        }
        void CheckForUpdate(bool manual)
        {
            if (string.IsNullOrEmpty(cfg.UpdateUrl))
            {
                if (manual && IsHandleCreated)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (MessageBox.Show("Nenhuma URL de atualização configurada.\n\nAbrir as configurações pra colar a URL do manifest.json agora?",
                            "Atualizar app", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes) ShowSettings();
                    });
                }
                return;
            }
            try
            {
                string json;
                using (WebClient wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "MHWildsFarmCheck/" + CurrentVersion);
                    json = wc.DownloadString(cfg.UpdateUrl).TrimStart('\uFEFF');
                }
                JavaScriptSerializer js = new JavaScriptSerializer();
                Dictionary<string, object> d = js.Deserialize<Dictionary<string, object>>(json);
                string newVer = d.ContainsKey("version") ? Convert.ToString(d["version"]) : "";
                string dl = d.ContainsKey("downloadUrl") ? Convert.ToString(d["downloadUrl"]) : "";
                string sha = d.ContainsKey("sha256") ? Convert.ToString(d["sha256"]) : "";
                string notes = d.ContainsKey("notes") ? Convert.ToString(d["notes"]) : "";
                if (string.IsNullOrEmpty(newVer) || string.IsNullOrEmpty(dl)) return;
                if (ParseVersion(newVer) <= ParseVersion(CurrentVersion)) return;
                if (!manual && !string.IsNullOrEmpty(cfg.IgnoredUpdateVersion) && newVer == cfg.IgnoredUpdateVersion) return;

                string capturedVer = newVer, capturedDl = dl, capturedSha = sha, capturedNotes = notes;
                BeginInvoke((MethodInvoker)delegate
                {
                    string msg = "Nova versão disponível: v" + capturedVer + " (você está no v" + CurrentVersion + ").";
                    if (!string.IsNullOrEmpty(capturedNotes)) msg += "\n\n" + capturedNotes;
                    msg += "\n\nAtualizar agora? O app fecha, troca o .exe e reabre sozinho.";
                    if (MessageBox.Show(msg, "Atualização encontrada", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    {
                        cfg.IgnoredUpdateVersion = "";
                        SaveConfig();
                        Thread t = new Thread(delegate() { DownloadAndApply(capturedDl, capturedSha); });
                        t.IsBackground = true;
                        t.Start();
                    }
                    else
                    {
                        // Não perguntar de novo desta versão no auto-check (o botão manual continua funcionando)
                        cfg.IgnoredUpdateVersion = capturedVer;
                        SaveConfig();
                    }
                });
            }
            catch (Exception ex)
            {
                if (manual && IsHandleCreated)
                {
                    string capturedMsg = ex.Message;
                    BeginInvoke((MethodInvoker)delegate
                    {
                        MessageBox.Show("Não consegui verificar atualizações:\n" + capturedMsg + "\n\nConfira a URL nas configurações.", "Atualizar app");
                    });
                }
            }
        }

        string Sha256Of(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(path))
            {
                byte[] h = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        void DownloadAndApply(string url, string expectedSha)
        {
            string capturedErr = null;
            try
            {
                string dir = AppDirPath();
                string newExe = Path.Combine(dir, "update_temp.exe");
                try { Directory.CreateDirectory(dir); }
                catch { newExe = Path.Combine(Path.GetTempPath(), "MHWildsFarmCheck_update.exe"); dir = Path.GetTempPath(); }
                if (File.Exists(newExe)) { try { File.Delete(newExe); } catch { } }
                using (WebClient wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "MHWildsFarmCheck/" + CurrentVersion);
                    wc.DownloadFile(url, newExe);
                }
                if (!string.IsNullOrEmpty(expectedSha) && !expectedSha.Equals(Sha256Of(newExe), StringComparison.OrdinalIgnoreCase))
                    throw new Exception("O SHA256 do arquivo baixado não bateu com o manifesto. Atualização cancelada por segurança.");
                if (new FileInfo(newExe).Length < 10240) throw new Exception("O arquivo baixado parece pequeno demais pra ser o app.");

                string appExe = Path.GetFullPath(Application.ExecutablePath);
                string scriptPath = Path.Combine(dir, "mh_update.ps1");
                int pid = System.Diagnostics.Process.GetCurrentProcess().Id;
                string script =
                    "param([string]$AppPath,[string]$NewPath,[int]$PidToWait)\n" +
                    "for ($i=0; $i -lt 60; $i++) { if (-not (Get-Process -Id $PidToWait -ErrorAction SilentlyContinue)) { break }; Start-Sleep -Milliseconds 500 }\n" +
                    "Start-Sleep -Milliseconds 400\n" +
                    "try { Copy-Item -LiteralPath $NewPath -Destination $AppPath -Force -ErrorAction Stop } catch { }\n" +
                    "try { Remove-Item -LiteralPath $NewPath -Force -ErrorAction SilentlyContinue } catch { }\n" +
                    "Start-Process -FilePath $AppPath\n" +
                    "Remove-Item -LiteralPath $PSCommandPath -Force -ErrorAction SilentlyContinue\n";
                File.WriteAllText(scriptPath, script, Encoding.UTF8);
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + scriptPath + "\" -AppPath \"" + appExe + "\" -NewPath \"" + newExe + "\" -PidToWait " + pid;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                System.Diagnostics.Process.Start(psi);
                BeginInvoke((MethodInvoker)delegate { Close(); });
                return;
            }
            catch (Exception ex) { capturedErr = ex.Message; }
            if (capturedErr != null)
            {
                string msg = capturedErr;
                try { BeginInvoke((MethodInvoker)delegate { MessageBox.Show("A atualização falhou:\n" + msg, "Ops"); }); } catch { }
            }
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
