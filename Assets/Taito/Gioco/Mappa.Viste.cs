using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Le viste della mappa (parte 1): il colore dei blocchi e delle pedine per la domanda di ogni vista. Solo lettura
    /// della partita, con <see cref="DatiViste"/>. Potere, Influenze e Legami tengono i colori di chi tiene l'isolato;
    /// Qualita', Consenso e Paura colorano il terreno a gradini. Nella vista Paura restano a colori solo chi si piega o
    /// e' diviso per paura. [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        /// <summary>Quanto restano alti i parchi nella vista Legami.</summary>
        public const float AltezzaNeiLegami = 0.15f;

        public Vista Vista { get; private set; }

        /// <summary>Parte 4: la previsione dei crediti per la vista Soldi, rifatta a ogni Aggiorna.</summary>
        private PrevisioneCrediti _previsioneSoldi;

        /// <summary>La vista Qualita' (T35): i blocchi per qualita' della vita invece che per fazione.</summary>
        public bool InVistaQualita => Vista == Vista.Qualita;

        public void MostraQualita(bool qualita) => MostraVista(qualita ? Vista.Qualita : Vista.Potere);

        public void MostraVista(Vista vista)
        {
            if (Vista == vista) return;
            Vista = vista;
            Aggiorna(0.25f);
        }

        /// <summary>Il colore del blocco nella vista.</summary>
        private Color ColoreBlocco(Isolato isolato)
        {
            switch (Vista)
            {
                case Vista.Qualita when _partita.Parametri.QualitaEMerito:
                    return Esadecimale(VistaQualita.Gradini[VistaQualita.Gradino(isolato.Qualita)]);
                case Vista.Consenso:
                    return Esadecimale(DatiViste.TerrenoConsenso[
                        DatiViste.Gradino(DatiViste.Media(_partita, isolato.Id, IdFazione.Giocatore, Grandezza.Sostegno))]);
                case Vista.Paura:
                    return Esadecimale(DatiViste.TerrenoPaura[
                        DatiViste.Gradino(DatiViste.Media(_partita, isolato.Id, IdFazione.Rivale, Grandezza.Paura))]);
                case Vista.Soldi:
                    _previsioneSoldi ??= _partita.PrevisioneCrediti(IdFazione.Giocatore);
                    return Esadecimale(DatiViste.ColoriSoldi[(int)DatiViste.Soldi(_partita, _previsioneSoldi, isolato.Id)]);
                default:
                    return Colori.DellIsolato(_partita, isolato);
            }
        }

        private readonly Renderer[][] _tratteggiVoce = new Renderer[Rete.NumeroIsolati][];

        /// <summary>
        /// Parte 1: con un parco in mano, il tratteggio nel tuo colore sugli isolati dove potrebbe arrivare la sua voce
        /// (null o vuoto: nessuno).
        /// </summary>
        public void MostraDoveArrivaLaVoce(IReadOnlyCollection<int> isolati)
        {
            if (_materialeCornici == null) return;
            for (int i = 0; i < _tratteggiVoce.Length; i++)
            {
                bool qui = isolati != null && isolati.Contains(i);
                if (!qui && _tratteggiVoce[i] == null) continue;
                if (_tratteggiVoce[i] == null)
                {
                    _tratteggiVoce[i] = new Renderer[4 * TrattiniPerLato];
                    for (int k = 0; k < _tratteggiVoce[i].Length; k++)
                    {
                        _tratteggiVoce[i][k] = Crea(PrimitiveType.Cube, $"Voce {i}: trattino {k}", _materialeCornici, transform, false);
                        Colora(_tratteggiVoce[i][k], Colori.TuSeguaci);
                    }
                }

                MettiTratteggio(_tratteggiVoce[i], qui ? i : (int?)null);
            }
        }

        private static readonly Aspetto Grigio = new Aspetto(Tinta.Grigia, Tinta.Grigia, null, false);

        /// <summary>L'aspetto della persona nella vista: nella vista Paura grigia se non c'entra con la paura.</summary>
        private Aspetto AspettoNellaVista(Abitante abitante) =>
            Vista == Vista.Paura && !DatiViste.PerPaura(_partita, abitante) ? Grigio : AspettoPersona.Di(_partita, abitante);
    }
}
