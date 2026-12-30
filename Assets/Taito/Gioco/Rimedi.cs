using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// T72: una cosa da fare contro un problema, con il suo nome sul pulsante. <see cref="Motivo"/>: perche' adesso non conviene,
    /// anche se <c>PuoFare</c> direbbe di si' (la Difesa che sarebbe respinta); null se non c'e' niente da dire.
    /// </summary>
    public sealed record Rimedio(VoceAzione Voce, string Nome, string Motivo = null);

    /// <summary>
    /// T72: contro il sospetto e contro la paura, le azioni che servono davvero, e chi puo' fare da collaboratore in un isolato.
    /// Solo azioni che ci sono gia'; quelle che adesso non si possono restano, con il motivo. C# puro. [inventata per il gioco]
    /// </summary>
    public static class Rimedi
    {
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        /// <summary>Quante persone al massimo si propongono come collaboratore.</summary>
        public const int MassimoDaNominare = 3;

        /// <summary>Comprare il silenzio; togliere il pizzo e la copertura, se il sospetto viene (anche) da li'.</summary>
        public static List<Rimedio> DelSospetto(Partita p)
        {
            var rimedi = new List<Rimedio>
            {
                new Rimedio(ElencoAzioni.Voce(p, new Azione(Tu, TipoAzione.ComprareIlSilenzio)), Frasi.CompraIlSilenzio(p.Parametri))
            };
            ContoSospetto c = p.ContoDelSospetto(Tu);
            if (c.DalleAttivita > 0)
                foreach (Isolato b in p.Quartiere.Isolati)
                    if (ElencoAzioni.PizzoTuo(p, b.Id) && (!p.Parametri.SospettoSoloSePagano || p.PizzoPagatoQui(b.Id)))
                        rimedi.Add(new Rimedio(ElencoAzioni.Voce(p, new Azione(Tu, TipoAzione.TogliereIlPizzo, b.Id)), Frasi.TogliIlPizzoQui(b.Id)));
            if (c.DallaCopertura > 0)
                foreach (Attivita a in p.TutteLeAttivita().Where(a => a.Di == Tu && a.Copertura))
                    rimedi.Add(new Rimedio(ElencoAzioni.Voce(p, Azione.Copertura(Tu, a.Isolato, a.Id)), Frasi.TogliLaCoperturaQui(a.Isolato)));
            return rimedi;
        }

        /// <summary>
        /// Chi vedi, ti sostiene gia' abbastanza per seguirti e non ti segue solo per la paura del rivale: con loro Parlare non
        /// serve. Gli incerti no: non sai che cosa pensano.
        /// </summary>
        public static List<int> FermatiDallaPaura(Partita p, IReadOnlyList<int> persone)
        {
            ParametriSimulazione par = p.Parametri;
            if (!p.Fazione(Lui).InScena) return new List<int>();
            return persone.Where(id =>
            {
                Abitante a = p.Quartiere.Abitanti[id];
                return !p.Incerto(a) && p.PosizioneVista(a).Tipo == TipoPosizione.Diviso && a.Sostegno(Tu) >= par.SogliaSegue
                       && a.Sostegno(Lui) < par.SogliaSegue && a.Paura(Lui) >= par.SogliaSiPiega;
            }).ToList();
        }

        /// <summary>La Difesa negli isolati di chi ha paura (al massimo 2, prima dove sono di piu') e la denuncia del rivale.</summary>
        public static List<Rimedio> DellaPaura(Partita p, IReadOnlyList<int> haPaura, IReadOnlyList<string> nomi)
        {
            var rimedi = new List<Rimedio>();
            if (haPaura.Count == 0) return rimedi;
            foreach (int b in haPaura.GroupBy(id => p.Quartiere.Abitanti[id].Isolato).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Take(2).Select(g => g.Key))
            {
                Azione difesa = Azione.OrganizzareLaDifesa(Tu, b);
                EsitoDifesa e = p.PuoFare(difesa) == MotivoRifiuto.Nessuno ? p.Anteprima(difesa).Difesa : null;
                rimedi.Add(new Rimedio(ElencoAzioni.Voce(p, difesa), Frasi.DifesaQui(b), e != null && e.Respinta ? Frasi.SarebbeRespinta(e) : null));
            }

            Azione denuncia = Frasi.MiglioreDenuncia(p, out MotivoRifiuto motivo);
            (int tempo, int denaro) = p.CostoDi(denuncia);
            rimedi.Add(new Rimedio(new VoceAzione(denuncia, motivo, tempo, denaro),
                motivo == MotivoRifiuto.Nessuno ? Frasi.DenunciaCon(nomi, denuncia.Bersaglio) : Frasi.NomeAzione(TipoAzione.Denunciare)));
            return rimedi;
        }

        /// <summary>
        /// Chi si puo' nominare adesso in questo isolato, prima chi ti sostiene di piu'; vuoto con il motivo se nessuno. Chi e'
        /// incerto non si propone, a meno che lavori per te: si capirebbe che cosa pensa.
        /// </summary>
        public static List<VoceAzione> CollaboratoriDaNominare(Partita p, int isolato, out MotivoRifiuto perche)
        {
            var possibili = new List<VoceAzione>();
            perche = MotivoRifiuto.NonPuoCollaborare;
            foreach (Abitante a in p.Quartiere.Isolati[isolato].Abitanti.Where(a => !p.Incerto(a) || a.LavoraPer == Tu)
                         .OrderByDescending(a => p.Incerto(a) ? 0 : a.Sostegno(Tu)).ThenBy(a => a.Id))
            {
                VoceAzione voce = ElencoAzioni.Voce(p, new Azione(Tu, TipoAzione.NominareCollaboratore, a.Id));
                if (voce.Possibile) possibili.Add(voce);
                else if (voce.Motivo != MotivoRifiuto.NonPuoCollaborare) perche = voce.Motivo;
            }

            return possibili.Take(MassimoDaNominare).ToList();
        }
    }
}