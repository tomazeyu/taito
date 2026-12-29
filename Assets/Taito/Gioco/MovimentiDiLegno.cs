using System;
using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Paese di legno: i pezzi e le curve dei movimenti (<c>ev.js</c> della bozza). Ogni movimento dura al massimo
    /// <see cref="DurataMassima"/> secondi, non ferma il gioco e si sovrappone agli altri; con le animazioni spente le
    /// cose cambiano subito. [ispirata a: bozza "Paese di legno"]
    /// </summary>
    public static class MovimentiDiLegno
    {
        public const float DurataMassima = 2f;

        /// <summary>Un salto dell'uomo in cappotto, e quanti al massimo per giro (poi torna via).</summary>
        public const float DurataSalto = 0.35f, DurataRitorno = 0.4f;

        public const int SaltiMassimi = 4;

        /// <summary>Le assi: quanto ci mette una riga a rivoltarsi, e il ritardo da una riga alla successiva.</summary>
        public const float DurataRiga = 0.45f, RitardoRiga = 0.08f;

        /// <summary>Il saltello della gente: durata e altezze (scossa, festa, qualita').</summary>
        public const float DurataSaltello = 0.4f, AltoScossa = 0.07f, AltoFesta = 0.22f, AltoQualita = 0.08f;

        public const int SaltelliFesta = 3;

        /// <summary>Gli edifici: i pezzi che cadono, i pezzi che volano via, il cantiere che cresce o si abbassa.</summary>
        public const float DurataCaduta = 0.5f, RitardoPiano = 0.3f, DurataVolo = 0.75f, DurataCantiere = 0.4f, AltezzaCaduta = 2.4f;

        /// <summary>La staccionata che spunta o rientra nella tavola.</summary>
        public const float DurataStaccionata = 0.5f;

        /// <summary>Il cappotto della banda: scuro. Per le altre fazioni (te compreso) il loro colore.</summary>
        public static readonly Rgba CappottoBanda = Rgba.Hex(0x2B2A30);

        public static Rgba Cappotto(IdFazione fazione, bool banda) => banda ? CappottoBanda : TintaLegno.DellaFazione(fazione).Per(0.8f);

        /// <summary>Un rimbalzo: sale oltre 1 e si posa (<c>rimb</c> della bozza).</summary>
        public static float Rimbalzo(float u) => u < 0.6f ? (u / 0.6f) * (u / 0.6f) : 1f - (float)Math.Sin((u - 0.6f) / 0.4f * Math.PI) * 0.09f;

        public static float Morbido(float u) => u * u * (3f - 2f * u);

        /// <summary>Quanto dura la catena di salti dell'uomo in cappotto su <paramref name="persone"/> persone.</summary>
        public static float DurataCappotto(int persone) => Math.Min(persone, SaltiMassimi) * DurataSalto + DurataRitorno;

        /// <summary>
        /// L'uomo in cappotto: lungo cappotto tornito nel colore della fazione, bavero alzato, cappello a tesa, occhiali
        /// scuri. Un po' piu' grande della gente, perche' si veda saltare da una persona all'altra.
        /// </summary>
        public static Forma UomoInCappotto(Rgba cappotto)
        {
            var l = new Legnaiolo();
            Rgba scuro = cappotto.Per(0.7f), pelle = Rgba.Hex(0xE7B48A), cappello = Rgba.Hex(0x1F1D22);
            l.Cilindro(0.15f, 0.17f, 0.04f, scuro, 0f, 0f, 0f, 14);
            l.Tornio(new List<(float, float)> { (0.17f, 0f), (0.16f, 0.2f), (0.13f, 0.42f), (0.14f, 0.5f), (0.08f, 0.56f), (0f, 0.57f) }, cappotto, 0f, 0.04f, 0f, 16);
            // Il bavero alzato e i bottoni.
            l.Cilindro(0.085f, 0.11f, 0.08f, scuro, 0f, 0.53f, 0f, 14);
            for (int i = 0; i < 3; i++) l.Palla(0.016f, scuro.Per(0.7f), 0f, 0.18f + i * 0.1f, 0.15f - i * 0.008f, 6, 5);
            // La testa, gli occhiali, il cappello.
            l.Palla(0.11f, pelle, 0f, 0.7f, 0f, 12, 9);
            foreach (float x in new[] { -0.045f, 0.045f }) l.Scatola(0.07f, 0.035f, 0.02f, cappello, x, 0.7f, 0.1f);
            l.Cilindro(0.2f, 0.2f, 0.02f, cappello, 0f, 0.77f, 0f, 18);
            l.Cilindro(0.1f, 0.12f, 0.14f, cappello, 0f, 0.78f, 0f, 14);
            return l.Finisci();
        }
    }
}
