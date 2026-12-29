using System.Collections.Generic;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Dove comincia o finisce un arco.</summary>
    public enum Capo
    {
        /// <summary>La testa di una persona (id dell'abitante).</summary>
        Persona,

        /// <summary>La bandierina della sede di chi agisce (id dell'isolato di partenza).</summary>
        Sede,

        /// <summary>Il centro di un isolato (id dell'isolato): l'assemblea.</summary>
        CentroIsolato
    }

    /// <summary>
    /// Un arco della mappa viva (T23): da chi influenza a chi e' influenzato. Colore di chi agisce,
    /// linea piena se convince, tratteggiata se spaventa. <see cref="Gruppo"/> riunisce gli archi di una stessa
    /// mossa (un'assemblea, una difesa, una punizione): un gruppo grande parte scalato e con un fumetto solo.
    /// </summary>
    public sealed record Arco(
        Capo DaTipo,
        int Da,
        Capo ATipo,
        int A,
        IdFazione Chi,
        bool Spaventa,
        Causa Causa,
        double Peso,
        bool CambiaParte,
        int Gruppo)
    {
        public bool Contagio => Causa == Causa.Contagio;

        /// <summary>Un'azione del rivale (non il contagio, che e' il tempo che passa): si vede sempre.</summary>
        public bool AzioneDelRivale => Chi == IdFazione.Rivale && !Contagio;
    }

    /// <summary>
    /// Legge le variazioni nuove di <see cref="Partita.Cause"/> e ne fa gli archi (T23). Solo fatti veri: ogni arco
    /// nasce da una variazione. Tiene il conto di quante variazioni ha gia' letto per ogni abitante, quindi niente
    /// doppioni; le variazioni di uno stesso arco (paura e rancore di un'intimidazione) diventano un arco solo.
    /// Non tocca la partita: con le animazioni accese o spente la partita resta la stessa.
    /// [inventata per il gioco]
    /// </summary>
    public sealed class ArchiDaCause
    {
        private readonly int[] _lette;
        private readonly TipoPosizione[] _tipo;
        private readonly IdFazione?[] _fazione;

        /// <summary>Si comincia da adesso: le variazioni gia' nel registro non diventano archi.</summary>
        public ArchiDaCause(Partita partita)
        {
            int n = partita.Quartiere.Abitanti.Count;
            _lette = new int[n];
            _tipo = new TipoPosizione[n];
            _fazione = new IdFazione?[n];
            for (int id = 0; id < n; id++)
            {
                _lette[id] = partita.Cause.Di(id).Count;
                Ricorda(partita, id);
            }
        }

        /// <summary>Gli archi delle variazioni arrivate dall'ultima lettura, in ordine di abitante e di variazione.</summary>
        public List<Arco> Leggi(Partita partita)
        {
            var archi = new List<Arco>();
            var indice = new Dictionary<(Capo, int, Capo, int, IdFazione, Causa, bool), int>();
            var gruppi = new Dictionary<(Causa, IdFazione, Capo, int), int>();
            var cambiati = new HashSet<int>();

            int n = _lette.Length;
            for (int id = 0; id < n; id++)
            {
                Posizione ora = partita.PosizioneDi(partita.Quartiere.Abitanti[id]);
                if (ora.Tipo != _tipo[id] || ora.Fazione != _fazione[id]) cambiati.Add(id);
                Ricorda(partita, id);
            }

            for (int id = 0; id < n; id++)
            {
                IReadOnlyList<Variazione> cause = partita.Cause.Di(id);
                for (int i = _lette[id]; i < cause.Count; i++)
                {
                    Variazione v = cause[i];
                    Arco arco = DaVariazione(partita, v);
                    if (arco == null) continue;

                    var chiave = (arco.DaTipo, arco.Da, arco.ATipo, arco.A, arco.Chi, arco.Causa, arco.Spaventa);
                    if (indice.TryGetValue(chiave, out int gia))
                    {
                        archi[gia] = archi[gia] with { Peso = archi[gia].Peso + arco.Peso };
                        continue;
                    }

                    // Una mossa sola: stessa causa e chi agisce, stessa origine (persona) o stesso isolato d'arrivo.
                    var mossa = arco.DaTipo == Capo.Persona && arco.Causa != Causa.Assemblea
                        ? (arco.Causa, arco.Chi, Capo.Persona, arco.Da)
                        : (arco.Causa, arco.Chi, Capo.CentroIsolato, IsolatoDi(partita, arco.ATipo, arco.A));
                    if (!gruppi.TryGetValue(mossa, out int gruppo))
                    {
                        gruppo = gruppi.Count;
                        gruppi.Add(mossa, gruppo);
                    }

                    bool cambia = arco.ATipo == Capo.Persona && cambiati.Contains(arco.A);
                    indice.Add(chiave, archi.Count);
                    archi.Add(arco with { CambiaParte = cambia, Gruppo = gruppo });
                }

                _lette[id] = cause.Count;
            }

            return archi;
        }

        private void Ricorda(Partita partita, int id)
        {
            Posizione p = partita.PosizioneDi(partita.Quartiere.Abitanti[id]);
            _tipo[id] = p.Tipo;
            _fazione[id] = p.Fazione;
        }

        private static int IsolatoDi(Partita partita, Capo tipo, int id) =>
            tipo == Capo.Persona ? partita.Quartiere.Abitanti[id].Isolato : id;

        /// <summary>
        /// La regola di una variazione (T23). Con IdOrigine: da quella persona. Senza: dalla sede di chi agisce.
        /// L'assemblea va dai partecipanti al centro dell'isolato. Niente archi per il tempo che passa, il presidio,
        /// il pizzo, le idee in concorrenza, il costo del controllo, lo scontro, la rivolta e gli eventi.
        /// </summary>
        public static Arco DaVariazione(Partita partita, Variazione v)
        {
            double peso = System.Math.Abs(v.Quantita);
            int a = v.IdAbitante;
            bool cresceLaPaura = v.Grandezza == Grandezza.Paura && v.Quantita > 0;

            switch (v.Causa)
            {
                case Causa.Contagio:
                    return v.IdOrigine.HasValue ? DaPersona(v.IdOrigine.Value, a, v.Fazione, false, v.Causa, peso) : null;

                case Causa.Parlare:
                case Causa.FareUnFavore:
                    if (v.Grandezza == Grandezza.Rancore) return DallaSede(partita, a, v.Fazione, false, v.Causa, 0);
                    return DallaSede(partita, a, v.Fazione, cresceLaPaura, v.Causa, peso);

                case Causa.Aiutare:
                    return v.IdOrigine.HasValue
                        ? DaPersona(v.IdOrigine.Value, a, v.Fazione, false, v.Causa, peso)
                        : DallaSede(partita, a, v.Fazione, false, v.Causa, peso);

                case Causa.ChiedereAUnMilitante:
                    // Il militante convince i vicini; oppure un vicino riferisce al rivale e il militante ha paura.
                    if (!v.IdOrigine.HasValue) return null;
                    return DaPersona(v.IdOrigine.Value, a, v.Fazione, v.Grandezza == Grandezza.Paura, v.Causa, peso);

                case Causa.Incarico:
                    // T61: il militante con l'incarico verso chi ha ascoltato; la sua paura non fa archi.
                    if (!v.IdOrigine.HasValue || v.IdOrigine.Value == a) return null;
                    return DaPersona(v.IdOrigine.Value, a, v.Fazione, false, v.Causa, peso);

                case Causa.OrganizzareLaDifesa:
                {
                    // Cala la paura dell'altra fazione: agisce chi organizza.
                    IdFazione chi = v.Grandezza == Grandezza.Paura ? Altra(v.Fazione) : v.Fazione;
                    return DallaSede(partita, a, chi, cresceLaPaura, v.Causa, peso);
                }

                case Causa.Intimidire:
                case Causa.PunizioneEsemplare:
                    // Sul bersaglio dalla sede; ai conoscenti (o all'isolato) dal bersaglio.
                    return v.IdOrigine.HasValue && v.IdOrigine.Value != a
                        ? DaPersona(v.IdOrigine.Value, a, v.Fazione, true, v.Causa, peso)
                        : DallaSede(partita, a, v.Fazione, true, v.Causa, peso);

                case Causa.Contraccolpo:
                    // La punizione si ritorce: guadagna l'altra fazione, dal bersaglio.
                    return v.IdOrigine.HasValue && v.IdOrigine.Value != a
                        ? DaPersona(v.IdOrigine.Value, a, v.Fazione, false, v.Causa, peso)
                        : DallaSede(partita, a, v.Fazione, false, v.Causa, peso);

                case Causa.Assemblea:
                    return new Arco(Capo.Persona, a, Capo.CentroIsolato, partita.Quartiere.Abitanti[a].Isolato, v.Fazione,
                        false, v.Causa, peso, false, 0);

                default:
                    return null;
            }
        }

        private static Arco DaPersona(int da, int a, IdFazione chi, bool spaventa, Causa causa, double peso) =>
            new Arco(Capo.Persona, da, Capo.Persona, a, chi, spaventa, causa, peso, false, 0);

        private static Arco DallaSede(Partita partita, int a, IdFazione chi, bool spaventa, Causa causa, double peso) =>
            new Arco(Capo.Sede, partita.Fazione(chi).IsolatoDiPartenza, Capo.Persona, a, chi, spaventa, causa, peso, false, 0);

        private static IdFazione Altra(IdFazione f) => f == IdFazione.Giocatore ? IdFazione.Rivale : IdFazione.Giocatore;
    }
}
