using System.Linq;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Passo D, parte 4 (T29): il totale dell'anteprima, uguale per tutte le azioni, dai numeri veri del nucleo.
    public static partial class Frasi
    {
        private static readonly (Grandezza, IdFazione)[] OrdineDelleGrandezze =
        {
            (Simulazione.Grandezza.Sostegno, IdFazione.Giocatore), (Simulazione.Grandezza.Paura, IdFazione.Giocatore),
            (Simulazione.Grandezza.Rancore, IdFazione.Giocatore), (Simulazione.Grandezza.Sostegno, IdFazione.Rivale),
            (Simulazione.Grandezza.Paura, IdFazione.Rivale), (Simulazione.Grandezza.Rancore, IdFazione.Rivale),
        };

        /// <summary>Le persone toccate dall'anteprima: chi ha una variazione certa o e' tra i coinvolti, in ordine di id.</summary>
        public static List<int> PersoneDellAnteprima(Anteprima a)
        {
            var persone = new SortedSet<int>(a.Coinvolti);
            foreach (Variazione v in a.Variazioni) persone.Add(v.IdAbitante);
            return new List<int>(persone);
        }

        /// <summary>
        /// Il totale nel riquadro: "9 persone, sostegno a te +46 in tutto, 2 mezze giornate. Una persona comincia a
        /// seguirti." Per la Difesa: a quanti toglie paura e quanta, o che non aiuta nessuno. Con un tiro: la sua
        /// probabilita'.
        /// </summary>
        public static string TotaleAnteprima(Anteprima a, Azione azione, Partita partita)
        {
            TipoAzione tipo = azione.Tipo;
            TipoRivale rivale = partita.Rivale;
            string costo = Costo(a.Tempo, a.Denaro);
            var testo = new List<string>();

            // T35: il parco non cambia niente subito; si dice che cosa succedera' e quando.
            if (tipo == TipoAzione.ParcoConIVicini || tipo == TipoAzione.ParcoAPagamento)
                return AnteprimaParco(partita, azione, a.Tempo, a.Denaro);

            // T32: respinta. L'avviso con i numeri va in cima al riquadro (AvvisoDifesa); qui quello che fa lo stesso.
            if (tipo == TipoAzione.OrganizzareLaDifesa && a.Difesa != null && a.Difesa.Respinta)
            {
                testo.Add(LoStessoDellaRespinta(a, azione, partita));
                testo.AddRange(CambiDiPosizione(a, partita));
                return string.Join(" ", testo);
            }

            if (tipo == TipoAzione.OrganizzareLaDifesa)
            {
                int aiutati = 0;
                double tolta = 0;
                foreach (Variazione v in a.Variazioni)
                {
                    if (v.Causa != Simulazione.Causa.OrganizzareLaDifesa || v.Grandezza != Simulazione.Grandezza.Paura) continue;
                    aiutati++;
                    tolta += v.Quantita;
                }

                string paura = Grandezza(Simulazione.Grandezza.Paura, IdFazione.Rivale, rivale);
                if (aiutati > 0) testo.Add($"Toglie {paura} a {Persone(aiutati)}: {ConSegno(tolta)} in tutto, {costo}.");
                else
                {
                    // A5: la paura cala solo a chi ha sostegno da seguirti; si dice quale delle due cose manca.
                    bool qualcuno = false;
                    foreach (Abitante ab in partita.Quartiere.Isolati[azione.Bersaglio].Abitanti)
                        qualcuno |= ab.Sostegno(IdFazione.Giocatore) >= partita.Parametri.SogliaSegue;
                    testo.Add(qualcuno
                        ? $"Non toglie paura a nessuno: chi ti segue qui non ha {paura}. {Maiuscola(costo)}."
                        : $"Non toglie paura a nessuno: qui nessuno ti segue. {Maiuscola(costo)}.");
                }
            }

            var somme = new Dictionary<(Grandezza, IdFazione), double>();
            foreach (Variazione v in a.Variazioni)
            {
                if (tipo == TipoAzione.OrganizzareLaDifesa && v.Causa == Simulazione.Causa.OrganizzareLaDifesa) continue;
                somme.TryGetValue((v.Grandezza, v.Fazione), out double s);
                somme[(v.Grandezza, v.Fazione)] = s + v.Quantita;
            }

            var parti = new List<string>();
            foreach ((Grandezza g, IdFazione f) in OrdineDelleGrandezze)
                if (somme.TryGetValue((g, f), out double s) && System.Math.Abs(s) >= 0.05)
                    parti.Add($"{Grandezza(g, f, rivale)} {ConSegno(s)} in tutto");

            if (tipo != TipoAzione.OrganizzareLaDifesa)
            {
                List<int> persone = PersoneDellAnteprima(a);
                if (persone.Count == 0 && parti.Count == 0) testo.Add($"Nessuno cambia subito. {Maiuscola(costo)}.");
                else if (parti.Count > 0) testo.Add($"{Persone(persone.Count)}, {string.Join(", ", parti)}, {costo}.");
                else
                {
                    bool alMassimo = persone.TrueForAll(id => Visti.Valore(partita, partita.Quartiere.Abitanti[id], Simulazione.Grandezza.Sostegno, IdFazione.Giocatore) >= 99.95);
                    testo.Add($"{Persone(persone.Count)}, ma nessuno cambia{(alMassimo ? ": hanno già il sostegno al massimo" : "")}. {Maiuscola(costo)}.");
                }
            }
            else if (parti.Count > 0)
            {
                // La difesa respinta (V31) tocca i militanti: si dice anche questo.
                testo.Add($"Poi {string.Join(", ", parti)}.");
            }

            if (tipo == TipoAzione.OrganizzareLaDifesa) testo.Add(Protezione(a, azione.Bersaglio, partita));
            testo.AddRange(CambiDiPosizione(a, partita));
            if (a.Tiro != null && a.Tiro.Tipo == TipoTiro.Scontro)
                testo.Add($"Scontro tra uomini: vinci con probabilità {Percento(a.Tiro.Probabilita)}. Il resto dipende da come va.");
            if (a.Tiro != null && a.Tiro.Tipo == TipoTiro.FestaRovinata)
                testo.Add($"{Percento(a.Tiro.Probabilita)} che la banda la rovini: allora metà effetto e paura della banda +{Numero(partita.Parametri.PauraFestaRovinata)}; il conto sopra è quello sicuro.");
            if (a.Tiro != null && a.Tiro.Tipo == TipoTiro.PortareViaUnUomo)
                testo.Add(EsitiPortareVia(a.Tiro.Probabilita, azione.Bersaglio, partita));
            if (a.Tiro != null && a.Tiro.Tipo == TipoTiro.Trattativa) // rivale vivo 4b
                testo.Add($"Accetta con probabilità {Percento(a.Tiro.Probabilita)}: se accetta, {Minuscola(NomeProposta(azione.Proposta))} come sopra; se rifiuta, spendi solo la mezza giornata.");
            return string.Join(" ", testo);
        }

        /// <summary>Se dopo la Difesa l'isolato e' protetto dalle intimidazioni, e fino a quando (dalla copia del nucleo).</summary>
        private static string Protezione(Anteprima a, int isolato, Partita partita)
        {
            string uomini = DifesaNonFermaGliUomini(partita, isolato) is string u ? " " + u : ""; // T50
            foreach (DifesaNuova d in a.Difese)
                if (d.Fazione == IdFazione.Giocatore && d.Isolato == isolato)
                    return $"Niente intimidazioni qui fino alla settimana {d.FinoA}.{uomini}";
            int gia = partita.Quartiere.Isolati[isolato].DifesoFinoA(IdFazione.Giocatore);
            return gia >= partita.SettimanaInCorso
                ? $"Era già difeso fino alla settimana {gia}."
                : $"La difesa viene respinta: qui gli uomini {DelRivale(partita.Rivale)} sono più dei tuoi militanti. Niente protezione.";
        }

        private static string DelRivale(TipoRivale rivale) => rivale == TipoRivale.BandaDelMercato ? "della banda" : "dell'attivista rivale";

        /// <summary>"Una persona comincia a seguirti.", "3 persone passano con la banda."</summary>
        /// Fermento 3c: degli incerti non si dice se cambiano, solo che non si sa.
        private static List<string> CambiDiPosizione(Anteprima a, Partita partita)
        {
            TipoRivale rivale = partita.Rivale;
            const IdFazione tu = IdFazione.Giocatore, lui = IdFazione.Rivale;
            string ilRivale = IlRivale(rivale);
            var gruppi = new List<(string Uno, string Tanti, int Quanti)>();
            void Conta(string uno, string tanti)
            {
                int i = gruppi.FindIndex(g => g.Uno == uno);
                if (i < 0) gruppi.Add((uno, tanti, 1));
                else gruppi[i] = (uno, tanti, gruppi[i].Quanti + 1);
            }

            foreach (CambioDiPosizione c in a.Cambi)
            {
                if (partita.Incerto(partita.Quartiere.Abitanti[c.IdAbitante])) continue;
                if (c.Dopo.Segue(tu) && !c.Prima.Segue(tu)) Conta("comincia a seguirti", "cominciano a seguirti");
                else if (c.Dopo.SiPiega(tu) && !c.Prima.SiPiega(tu)) Conta("comincia a piegarsi a te", "cominciano a piegarsi a te");
                else if (c.Prima.StaCon(tu) && !c.Dopo.StaCon(tu)) Conta("smette di stare con te", "smettono di stare con te");
                else if (c.Dopo.StaCon(lui) && !c.Prima.StaCon(lui)) Conta($"passa con {ilRivale}", $"passano con {ilRivale}");
                else if (c.Prima.StaCon(lui) && !c.Dopo.StaCon(lui)) Conta($"lascia {ilRivale}", $"lasciano {ilRivale}");
                else Conta("cambia posizione", "cambiano posizione");
            }

            var frasi = new List<string>();
            foreach ((string uno, string tanti, int quanti) in gruppi)
                frasi.Add(quanti == 1 ? $"Una persona {uno}." : $"{quanti} persone {tanti}.");
            int incerti = PersoneDellAnteprima(a).Count(id => partita.Incerto(partita.Quartiere.Abitanti[id]));
            if (incerti > 0) frasi.Add(incerti == 1 ? "Di 1 incerto non si sa se cambia posizione." : $"Di {incerti} incerti non si sa se cambiano posizione.");
            return frasi;
        }

        /// <summary>Sopra la testa, per chi cambierebbe posizione: "ti segue", "si piega a te".</summary>
        public static string PosizioneBreve(Posizione posizione, TipoRivale rivale) => Minuscola(Posizione(posizione, rivale));
    }
}
