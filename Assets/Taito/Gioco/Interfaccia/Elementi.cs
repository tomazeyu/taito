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

        /// <summary>
        /// Un'azione: se si puo' fare, un pulsante con nome, costo, effetto e rischi;
        /// se no, una riga compatta con il motivo (da PuoFare, scritto in Frasi).
        /// </summary>
        public static VisualElement PulsanteAzione(VoceAzione voce, Partita partita, Action<Simulazione.Azione> fai, string nome = null, bool dettagli = true)
        {
            nome ??= Frasi.NomeAzione(voce.Tipo);
            if (!voce.Possibile)
            {
                // Compatta: una riga sola, nome in grassetto e motivo.
                return Testo($"<b>{nome}</b>  {Frasi.Rifiuto(voce.Motivo, partita)}", "azione-spenta");
            }

            Button pulsante = Pulsante("", () => fai(voce.Azione), "azione");
            VisualElement testa = Blocco("riga", "azione-testa");
            testa.Add(Testo(nome, "azione-nome"));
            testa.Add(Testo(Frasi.Costo(voce.Tempo, voce.Denaro), "azione-costo"));
            pulsante.Add(testa);
            if (!dettagli) return pulsante;
            pulsante.Add(Testo(Frasi.Effetto(voce.Tipo, partita.Parametri), "azione-effetto"));
            string rischio = Frasi.Rischio(voce.Tipo, partita.Parametri, partita.Rivale);
            if (rischio.Length > 0) pulsante.Add(Testo("Rischio: " + rischio, "azione-rischio"));
            return pulsante;
        }

        /// <summary>
        /// Un gruppo di azioni: prima quelle possibili, per intero; poi quelle spente, una riga per motivo
        /// (per esempio durante un evento: tutte in una riga sola invece della stessa frase ripetuta).
        /// </summary>
        public static void Azioni(VisualElement dove, IEnumerable<VoceAzione> voci, Partita partita, Action<Simulazione.Azione> fai)
        {
            List<VoceAzione> elenco = voci.ToList();
            foreach (VoceAzione voce in elenco.Where(v => v.Possibile)) dove.Add(PulsanteAzione(voce, partita, fai));
            foreach (var motivo in elenco.Where(v => !v.Possibile).GroupBy(v => Frasi.Rifiuto(v.Motivo, partita)))
            {
                string nomi = string.Join(" · ", motivo.Select(v => Frasi.NomeAzione(v.Tipo)));
                dove.Add(Testo($"<b>{nomi}</b>  {motivo.Key}", "azione-spenta"));
            }
        }
    }
}
