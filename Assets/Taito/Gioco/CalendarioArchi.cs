using System;
using System.Collections.Generic;
using System.Linq;

namespace Taito.Gioco
{
    /// <summary>Che fumetto puo' avere un capo dell'arco.</summary>
    public enum TipoFumetto
    {
        Nessuno,

        /// <summary>Tre puntini.</summary>
        Puntini,

        /// <summary>Una frase corta.</summary>
        Frase
    }

    /// <summary>Un arco che parte adesso, con i fumetti che gli spettano (prima delle regole dei fumetti vivi).</summary>
    public sealed record ArcoInPartenza(Arco Arco, bool Sottile, TipoFumetto Parla, TipoFumetto Ascolta);

    /// <summary>
    /// Quando partono gli archi (T23). Tempo reale: chi lo usa passa i secondi veri, anche in pausa (in pausa gli archi
    /// scorrono come a 1x); con la guida aperta passa 0. Dopo un'azione partono subito. Dopo uno scatto si distribuiscono
    /// nei primi <see cref="SecondiDopoLoScatto"/> secondi divisi per la velocita', con al massimo
    /// <see cref="ContagiPerSettimana"/> archi di contagio: prima chi ha cambiato parte, poi le variazioni piu' grandi.
    /// Le azioni del rivale passano sempre. Una mossa su molte persone (assemblea, difesa, punizione) parte scalata in
    /// circa <see cref="SecondiDelGruppo"/> secondi, con archi sottili e in tutto un fumetto con la frase e uno con i
    /// puntini. Nessun arco si perde: una lettura nuova non toglie quelli che aspettano.
    /// C# puro, senza UnityEngine. [inventata per il gioco]
    /// </summary>
    public sealed class CalendarioArchi
    {
        public const double SecondiDopoLoScatto = 6.5;
        public const int ContagiPerSettimana = 12;
        public const double SecondiDelGruppo = 1.0;

        /// <summary>Da quanti archi una mossa e' "su molte persone".</summary>
        public const int GruppoGrande = 4;

        /// <summary>Tetto di sicurezza della coda (un fotogramma lunghissimo, molte settimane di fila): si tolgono i piu' vecchi.</summary>
        public const int MassimoInCoda = 120;

        private readonly List<(double Quando, ArcoInPartenza Arco)> _coda = new List<(double, ArcoInPartenza)>();
        private double _ora;

        public int InCoda => _coda.Count;

        /// <summary>Archi di un'azione o di una scelta: partono subito (i gruppi grandi, scalati).</summary>
        public void DopoLAzione(IReadOnlyList<Arco> archi) => Metti(archi, new HashSet<Arco>(archi), 0);

        /// <summary>Archi di uno scatto: tetto del contagio, precedenza, distribuiti nella finestra.</summary>
        public void DopoLoScatto(IReadOnlyList<Arco> archi, int velocita)
        {
            var tenuti = new HashSet<Arco>(archi.Where(a => !a.Contagio));
            foreach (Arco a in Precedenza(archi.Where(a => a.Contagio)).Take(ContagiPerSettimana)) tenuti.Add(a);
            Metti(archi, tenuti, SecondiDopoLoScatto / Math.Max(1, velocita));
        }

        /// <summary>Prima chi ha cambiato parte, poi le variazioni piu' grandi; a pari merito l'ordine di lettura.</summary>
        public static IEnumerable<Arco> Precedenza(IEnumerable<Arco> archi) =>
            archi.Select((a, i) => (a, i))
                .OrderByDescending(x => x.a.CambiaParte)
                .ThenByDescending(x => x.a.Peso)
                .ThenBy(x => x.i)
                .Select(x => x.a);

        private void Metti(IReadOnlyList<Arco> archi, HashSet<Arco> tenuti, double finestra)
        {
            // Una mossa = un posto nella finestra; dentro, gli archi si scalano. Azioni del rivale prima del contagio,
            // il contagio in ordine di precedenza.
            var mosse = new List<List<Arco>>();
            var perGruppo = new Dictionary<int, List<Arco>>();
            IEnumerable<Arco> ordinati = archi.Where(a => !a.Contagio && tenuti.Contains(a))
                .Concat(Precedenza(archi.Where(a => a.Contagio && tenuti.Contains(a))));
            foreach (Arco a in ordinati)
            {
                if (a.Contagio)
                {
                    mosse.Add(new List<Arco> { a });
                    continue;
                }

                if (!perGruppo.TryGetValue(a.Gruppo, out List<Arco> gruppo))
                {
                    gruppo = new List<Arco>();
                    perGruppo.Add(a.Gruppo, gruppo);
                    mosse.Add(gruppo);
                }

                gruppo.Add(a);
            }

            // Da adesso: quelli ancora in coda restano al loro posto, nessuno si perde.
            double inizio = _ora;
            for (int m = 0; m < mosse.Count; m++)
            {
                double quando = inizio + (mosse.Count > 1 ? finestra * m / mosse.Count : 0);
                List<Arco> mossa = mosse[m];
                bool grande = mossa.Count >= GruppoGrande;
                for (int k = 0; k < mossa.Count; k++)
                {
                    TipoFumetto fumetto = !grande ? TipoFumetto.Frase : k == 0 ? TipoFumetto.Frase : k == 1 ? TipoFumetto.Puntini : TipoFumetto.Nessuno;
                    // In un gruppo grande il fumetto e' uno solo per arco: a chi parla se e' una persona, se no a chi ascolta.
                    bool parlaPersona = mossa[k].DaTipo == Capo.Persona;
                    TipoFumetto parla = parlaPersona ? fumetto : TipoFumetto.Nessuno;
                    TipoFumetto ascolta = mossa[k].ATipo != Capo.Persona ? TipoFumetto.Nessuno
                        : !grande ? fumetto : parlaPersona ? TipoFumetto.Nessuno : fumetto;
                    double scala = grande ? SecondiDelGruppo * k / mossa.Count : 0;
                    _coda.Add((quando + scala, new ArcoInPartenza(mossa[k], grande, parla, ascolta)));
                }
            }

            _coda.Sort((a, b) => a.Quando.CompareTo(b.Quando));
            if (_coda.Count > MassimoInCoda) _coda.RemoveRange(0, _coda.Count - MassimoInCoda);
        }

        /// <summary>Fa passare i secondi reali; restituisce gli archi che partono adesso, nell'ordine.</summary>
        public List<ArcoInPartenza> Avanza(double secondi)
        {
            if (secondi > 0) _ora += secondi;
            var partono = new List<ArcoInPartenza>();
            int quanti = 0;
            while (quanti < _coda.Count && _coda[quanti].Quando <= _ora + 1e-9) partono.Add(_coda[quanti++].Arco);
            _coda.RemoveRange(0, quanti);
            return partono;
        }

        /// <summary>Partita nuova: niente piu' in coda.</summary>
        public void Svuota() => _coda.Clear();
    }

    /// <summary>
    /// I fumetti vivi (T23): uno per persona; al massimo <see cref="ConFraseInsieme"/> con la frase insieme, gli altri
    /// con i puntini. C# puro: tiene solo chi ha un fumetto e fino a quando.
    /// </summary>
    public sealed class RegoleFumetti
    {
        public const int ConFraseInsieme = 3;

        private readonly Dictionary<int, (double Fine, bool Frase)> _vivi = new Dictionary<int, (double, bool)>();
        private double _ora;

        public void Avanza(double secondi)
        {
            if (secondi > 0) _ora += secondi;
            foreach (int id in _vivi.Where(x => x.Value.Fine <= _ora).Select(x => x.Key).ToList()) _vivi.Remove(id);
        }

        public bool Ha(int persona) => _vivi.ContainsKey(persona);

        public int ConFrase => _vivi.Count(x => x.Value.Frase);

        /// <summary>Che fumetto puo' avere adesso questa persona: niente se ne ha gia' uno, puntini oltre il tetto.</summary>
        public TipoFumetto Chiedi(int persona, TipoFumetto voluto, double durata)
        {
            if (voluto == TipoFumetto.Nessuno || _vivi.ContainsKey(persona)) return TipoFumetto.Nessuno;
            TipoFumetto dato = voluto == TipoFumetto.Frase && ConFrase >= ConFraseInsieme ? TipoFumetto.Puntini : voluto;
            _vivi[persona] = (_ora + durata, dato == TipoFumetto.Frase);
            return dato;
        }

        /// <summary>Una reazione sulla persona: prende il posto del fumetto (frase e numero insieme), conta come frase.</summary>
        public void Reazione(int persona, double durata) => _vivi[persona] = (_ora + durata, true);

        public void Svuota() => _vivi.Clear();
    }
}
