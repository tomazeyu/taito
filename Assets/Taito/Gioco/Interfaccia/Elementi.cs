using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>Piccoli aiuti per costruire l'interfaccia in UI Toolkit. Gli stili stanno in Taito.uss.</summary>
    public static class Elementi
    {
        public static Label Testo(string testo, params string[] classi)
        {
            var etichetta = new Label(testo);
            foreach (string classe in classi) etichetta.AddToClassList(classe);
            return etichetta;
        }

        public static VisualElement Blocco(params string[] classi)
        {
            var blocco = new VisualElement();
            foreach (string classe in classi) blocco.AddToClassList(classe);
            return blocco;
        }

        /// <summary>Un pulsante che non prende il fuoco: Spazio resta la pausa e non "ripreme" il pulsante.</summary>
        public static Button Pulsante(string testo, Action clic, params string[] classi)
        {
            var pulsante = new Button(clic) { text = testo, focusable = false };
            foreach (string classe in classi) pulsante.AddToClassList(classe);
            return pulsante;
        }

        /// <summary>Una barretta orizzontale piena per la quota indicata (0-1).</summary>
        public static VisualElement Barretta(out VisualElement pieno, Color colore, params string[] classi)
        {
            VisualElement barretta = Blocco("barretta");
            foreach (string classe in classi) barretta.AddToClassList(classe);
            pieno = Blocco("barretta-piena");
            pieno.style.backgroundColor = colore;
            barretta.Add(pieno);
            return barretta;
        }

        public static void Riempi(VisualElement pieno, double quota) =>
            pieno.style.width = Length.Percent((float)Math.Max(0, Math.Min(1, quota)) * 100f);

        public static VisualElement Quadratino(Color colore, string classe = "quadratino")
        {
            VisualElement q = Blocco(classe);
            q.style.backgroundColor = colore;
            return q;
        }

        public static void Mostra(VisualElement elemento, bool visibile) =>
            elemento.style.display = visibile ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Il costo corto (T19): "1 ■ · 20 cr", dove ■ e' un quadratino giallo come quelli del tempo.</summary>
        public static VisualElement CostoBreve(int tempo, int denaro, int uomini = 0)
        {
            VisualElement costo = Blocco("costo-breve");
            if (uomini > 0)
            {
                costo.Add(Testo(uomini == 1 ? "1 uomo" : $"{uomini} uomini"));
                return costo;
            }

            if (tempo > 0)
            {
                costo.Add(Testo(tempo.ToString()));
                costo.Add(Quadratino(Colori.Selezione, "quadratino-costo"));
            }

            if (denaro > 0) costo.Add(Testo(tempo > 0 ? $"· {denaro} cr" : $"{denaro} cr"));
            if (tempo <= 0 && denaro <= 0) costo.Add(Testo("gratis"));
            return costo;
        }

        /// <summary>Effetto e rischio di un'azione, per il suggerimento al passaggio del mouse.</summary>
        public static string EffettoERischio(TipoAzione tipo, Partita partita, string nome = null, int? bersaglio = null)
        {
            // T32: la Difesa su un isolato preciso che verrebbe respinta: prima l'avviso, poi che cosa fa lo stesso.
            string respinta = tipo == TipoAzione.OrganizzareLaDifesa && bersaglio.HasValue ? Frasi.DifesaRespintaQui(partita, bersaglio.Value) : null;
            if (respinta != null) return $"{nome ?? Frasi.NomeAzione(tipo)}\n{respinta}";

            string testo = $"{nome ?? Frasi.NomeAzione(tipo)}\n{Frasi.Effetto(tipo, partita)}";
            // T28: quanto renderebbe il pizzo qui, adesso.
            if (tipo == TipoAzione.ChiedereIlPizzo && bersaglio.HasValue) testo += "\n" + Frasi.PizzoQui(partita, bersaglio.Value);
            string rischio = RischioDi(tipo, partita);
            return rischio.Length > 0 ? $"{testo}\nRischio: {rischio}" : testo;
        }

        /// <summary>Il rischio di un'azione; per reclutare (T28) anche il saldo di prima e di dopo. Vuoto se non ce n'e'.</summary>
        public static string RischioDi(TipoAzione tipo, Partita partita)
        {
            string rischio = Frasi.Rischio(tipo, partita.Parametri, partita.Rivale);
            if (tipo == TipoAzione.Reclutare)
            {
                string saldo = Frasi.SaldoConUominiInPiu(partita, 1, partita.CostoDi(tipo).Denaro, out bool attenzione);
                if (saldo.Length > 0) rischio += (rischio.Length > 0 ? " " : "") + (attenzione ? "Attenzione: " + Frasi.Minuscola(saldo) : saldo);
            }

            return rischio;
        }

        /// <summary>
        /// "Fai subito" nelle schede (T19): un pulsante di una riga, nome e costo, che agisce subito sulla persona
        /// o sull'isolato aperto (tramite Avvio.Esegui). Effetto e rischio al passaggio del mouse.
        /// </summary>
        public static Button RigaAzione(VoceAzione voce, Partita partita, Action<Azione> fai, Suggerimento suggerimento, string nome = null)
        {
            nome ??= Frasi.NomeBreve(voce.Tipo);
            // T73: che la Difesa qui non serve si legge sul pulsante, senza passarci sopra.
            if (voce.Tipo == TipoAzione.OrganizzareLaDifesa && Frasi.NonServeControIlRivale(partita, voce.Tipo) != null) nome += " (non serve)";
            Button pulsante = Pulsante("", () => fai(voce.Azione), "azione-riga");
            pulsante.Add(Testo(nome, "azione-riga-nome"));
            pulsante.Add(CostoBreve(voce.Tempo, voce.Denaro, voce.Tipo == TipoAzione.Presidiare ? voce.Azione.Quanti : 0));
            suggerimento?.Collega(pulsante, () => EffettoERischio(voce.Tipo, partita, nome, voce.Azione.Bersaglio));
            return pulsante;
        }

        /// <summary>
        /// "Fai subito" e poi "Non ora": le possibili come pulsanti di una riga, le altre in una riga sola
        /// con i motivi al passaggio del mouse.
        /// </summary>
        public static void FaiSubitoENonOra(VisualElement dove, IEnumerable<VoceAzione> voci, Partita partita, Action<Azione> fai, Suggerimento suggerimento)
        {
            List<VoceAzione> elenco = voci.ToList();
            List<VoceAzione> possibili = elenco.Where(v => v.Possibile).ToList();
            List<VoceAzione> no = elenco.Where(v => !v.Possibile).ToList();

            dove.Add(Testo(Frasi.FaiSubito.ToUpperInvariant(), "sezione"));
            foreach (VoceAzione voce in possibili) dove.Add(RigaAzione(voce, partita, fai, suggerimento));
            if (possibili.Count == 0) dove.Add(Testo("Niente, adesso.", "piccolo", "attenuato"));
            if (no.Count == 0) return;

            Label nonOra = Testo($"{Frasi.NonOra}: {string.Join(", ", no.Select(v => Frasi.Minuscola(Frasi.NomeBreve(v.Tipo))))}", "non-ora");
            suggerimento?.Collega(nonOra, () => string.Join("\n",
                no.Select(v => $"{Frasi.NomeBreve(v.Tipo)}: {Frasi.RifiutoAzione(v.Tipo, v.Motivo, partita)}")));
            dove.Add(nonOra);
        }

        /// <summary>
        /// T72: per chi ti sostiene gia' ma ha paura del rivale, le azioni che servono (Difesa nel suo isolato, denuncia), come
        /// pulsanti; quelle che adesso non si possono, con il motivo. Niente se non c'e' nessuno cosi'.
        /// </summary>
        public static void ControLaPaura(VisualElement dove, Partita p, IReadOnlyList<int> haPaura, IReadOnlyList<string> nomi,
            Action<Azione> fai, Suggerimento suggerimento)
        {
            List<Rimedio> rimedi = Rimedi.DellaPaura(p, haPaura, nomi);
            if (rimedi.Count == 0) return;
            dove.Add(Testo(Frasi.TitoloControLaPaura, "sezione"));
            foreach (Rimedio r in rimedi) dove.Add(RigaRimedio(r, p, fai, suggerimento));
        }

        /// <summary>T72: un rimedio: il pulsante se si puo', altrimenti la riga con il motivo.</summary>
        public static VisualElement RigaRimedio(Rimedio r, Partita p, Action<Azione> fai, Suggerimento suggerimento) =>
            r.Voce.Possibile && r.Motivo == null
                ? RigaAzione(r.Voce, p, fai, suggerimento, r.Nome)
                : Testo($"{r.Nome}: {Frasi.Minuscola(r.Motivo ?? Frasi.RifiutoAzione(r.Voce.Tipo, r.Voce.Motivo, p))}", "non-ora");

        /// <summary>Una barretta da 0 a 100 con la tacca della soglia (se c'e') e il valore a destra.</summary>
        /// <param name="unita">Scritta dopo il valore, per esempio "%".</param>
        public static VisualElement BarraSoglia(string nome, double valore, double? soglia, Color colore, double massimo = 100, string unita = "")
        {
            VisualElement riga = Blocco("barra-soglia-riga");
            riga.Add(Testo(nome, "barra-soglia-nome"));
            VisualElement barra = Blocco("barra-soglia");
            VisualElement piena = Blocco("barra-soglia-piena");
            piena.style.backgroundColor = colore;
            piena.style.width = Length.Percent((float)(100 * Math.Max(0, Math.Min(1, valore / massimo))));
            barra.Add(piena);
            if (soglia.HasValue)
            {
                VisualElement tacca = Blocco("tacca");
                tacca.style.left = Length.Percent((float)(100 * Math.Max(0, Math.Min(1, soglia.Value / massimo))));
                barra.Add(tacca);
            }

            riga.Add(barra);
            riga.Add(Testo(((int)Math.Round(valore)) + unita, "barra-soglia-valore"));
            return riga;
        }
    }
}
