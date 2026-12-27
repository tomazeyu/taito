using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>T50: le voci del conto settimanale della paura di un isolato.</summary>
    public enum VocePaura
    {
        /// <summary>Gli uomini nell'isolato (B2): la paura sale con il loro numero, la prudenza e la poca coesione.</summary>
        Uomini,
        /// <summary>Nessun uomo nell'isolato: la paura cala da sola.</summary>
        NessunUomo,
        /// <summary>Il posto di polizia aperto qui, se non l'ha corrotto chi fa paura.</summary>
        Polizia,
        /// <summary>Un covo aperto in un isolato accanto (non in uno del suo padrone).</summary>
        Covo,
        /// <summary>Un collaboratore dell'altra parte con l'ordine di difendere.</summary>
        Collaboratore
    }

    /// <summary>T50: una voce del conto, in media sulle persone dell'isolato. Quanti: gli uomini, per la voce Uomini.</summary>
    public sealed record RigaPaura(VocePaura Voce, double Quanto, int Quanti = 0);

    /// <summary>
    /// T50: il conto della paura verso una fazione nella prossima settimana, in media sulle persone dell'isolato, senza le
    /// azioni. Totale: quanto cambiera' davvero (la paura resta tra 0 e 100); le righe sono le spinte, una per causa.
    /// </summary>
    public sealed record ContoPaura(int Isolato, IdFazione Verso, double Media, double Totale, IReadOnlyList<RigaPaura> Righe);

    // Polizia chiara (T50): il conto della paura per la grafica. Solo lettura: rifa' i conti dello scatto senza cambiare niente.
    public sealed partial class Partita
    {
        /// <summary>
        /// Il conto della paura verso "verso" nell'isolato per la prossima settimana: le cause che ogni settimana la
        /// spostano da sole (uomini o nessun uomo, posto di polizia, covo accanto, collaboratore che difende), nell'ordine
        /// dello scatto. Le azioni (intimidire, difesa, eventi) non ci sono.
        /// </summary>
        public ContoPaura ContoDellaPaura(int isolato, IdFazione verso)
        {
            Isolato b = Quartiere.Isolati[isolato];
            ParametriSimulazione p = Parametri;
            int settimana = SettimanaInCorso;
            int n = b.Abitanti.Count;
            int uomini = b.Uomini(verso);

            // Le spinte di ogni persona, nell'ordine dello scatto: calo, polizia, uomini, covo, collaboratore.
            bool polizia = p.PoliziaPossibile && Aperto(b, TipoEdificio.Polizia) && PoliziaControDi(verso);
            int covi = 0;
            if (p.Lavori && p.CovoPossibile)
                foreach (Isolato vicino in Quartiere.Isolati)
                    if (Rete.Confinanti(vicino.Id, isolato) && Aperto(vicino, TipoEdificio.Covo)
                        && vicino.Edificio(TipoEdificio.Covo).Di == verso && b.TenutoDa != verso)
                        covi++;
            double difesa = 0;
            if (p.CollaboratoriPossibili)
                foreach (Collaboratore c in _collaboratori)
                    if (c.Isolato == isolato && c.Di != verso && c.Ordine == OrdineCollaboratore.Difendere
                        && PosizioneDi(Quartiere.Abitanti[c.Abitante]).StaCon(c.Di))
                        difesa += p.PauraDifendereCollaboratore * FattoreCollaboratore(Quartiere.Abitanti[c.Abitante]);

            double sommaUomini = 0, somma = 0, media = 0;
            foreach (Abitante a in b.Abitanti)
            {
                double prima = a.Paura(verso), ora = prima;
                if (uomini == 0) ora = Entro100(ora - p.CaloPaura);
                if (polizia) ora = Entro100(ora - p.CaloPauraPolizia);
                if (uomini > 0)
                {
                    double piu = p.PauraPerUomo * uomini * (0.5 + a.Prudenza / 100.0) * (1.5 - b.Coesione / 100.0);
                    if (verso == IdFazione.Rivale && b.FabbricaChiusaFinoA >= settimana) piu *= p.MoltiplicatorePauraFabbrica; // V46
                    sommaUomini += piu;
                    ora = Entro100(ora + piu);
                }

                for (int i = 0; i < covi; i++) ora = Entro100(ora + p.PauraCovo);
                if (difesa > 0) ora = Entro100(ora - difesa);
                somma += ora - prima;
                media += prima;
            }

            var righe = new List<RigaPaura>();
            if (n > 0)
            {
                if (uomini > 0) righe.Add(new RigaPaura(VocePaura.Uomini, sommaUomini / n, uomini));
                else righe.Add(new RigaPaura(VocePaura.NessunUomo, -p.CaloPaura));
                if (polizia) righe.Add(new RigaPaura(VocePaura.Polizia, -p.CaloPauraPolizia));
                if (covi > 0) righe.Add(new RigaPaura(VocePaura.Covo, p.PauraCovo * covi, covi));
                if (difesa > 0) righe.Add(new RigaPaura(VocePaura.Collaboratore, -difesa));
            }

            return new ContoPaura(isolato, verso, n == 0 ? 0 : media / n, n == 0 ? 0 : somma / n, righe);
        }
    }
}
