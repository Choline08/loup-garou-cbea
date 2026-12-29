using System;

namespace LoupGarou.Salon
{
    /// <summary>
    /// Où en sont les animations sur le téléphone du joueur. Tout est identique chez tous les joueurs
    /// (mêmes durées, même décor) : une animation ne doit jamais trahir un rôle.
    /// Les valeurs vont de 0 à 1 ; l'affichage les transforme en images.
    /// </summary>
    public sealed class AnimationsJoueur
    {
        /// <summary>Durées en secondes.</summary>
        public const float Fondu = 1.2f, LeverDeLune = 6f, Retournement = 0.35f, Dechirure = 0.9f;

        readonly CartesEnMain main;
        bool enPartie;
        string[] ids = new string[0];
        float[] faces = new float[0], pertes = new float[0];

        public AnimationsJoueur(CartesEnMain main) => this.main = main;

        /// <summary>0 : il fait jour. 1 : la nuit est tombée.</summary>
        public float Nuit { get; private set; }

        /// <summary>0 : la lune est cachée derrière le village. 1 : elle est en haut du ciel.</summary>
        public float Lune { get; private set; }

        /// <summary>0 : la carte montre son dos. 1 : elle montre sa face.</summary>
        public float Face(int carte) => carte < faces.Length ? faces[carte] : 0;

        /// <summary>0 : la carte est intacte. 1 : elle est complètement déchirée.</summary>
        public float Perte(int carte) => carte < pertes.Length ? pertes[carte] : 0;

        /// <summary>À appeler à chaque image, après CartesEnMain.Actualiser.</summary>
        public void Avancer(float secondes)
        {
            var etat = main.Etat;
            if (etat == null)
            {
                enPartie = false;
                ids = new string[0];
                faces = pertes = new float[0];
                Nuit = Lune = 0;
                return;
            }
            // Après un ralentissement du téléphone, l'animation reprend au lieu de sauter à la fin.
            secondes = Math.Min(secondes, 0.1f);
            bool arrivee = !enPartie;
            enPartie = true;

            if (etat.Moment == MomentPartie.Nuit)
            {
                // Les cartes disparaissent tout de suite, sans attendre la fin du fondu.
                RetournerSansAttendre();
                if (arrivee) Nuit = Lune = 1;
                else if (Nuit < 1) Nuit = Vers(Nuit, 1, secondes / Fondu);
                else Lune = Vers(Lune, 1, secondes / LeverDeLune);
                return;
            }

            Nuit = Vers(Nuit, 0, secondes / Fondu);
            if (Nuit <= 0) Lune = 0;

            // Au premier affichage (ou après une reconnexion), une carte déjà perdue l'est sans animation.
            bool nouvelles = ids.Length != etat.Cartes.Count;
            if (nouvelles)
            {
                ids = new string[etat.Cartes.Count];
                faces = new float[ids.Length];
                pertes = new float[ids.Length];
            }
            for (int i = 0; i < ids.Length; i++)
            {
                var carte = etat.Cartes[i];
                if (nouvelles) pertes[i] = carte.Perdue ? 1 : 0;
                // Une autre carte a pris la place : ne pas montrer sa face pendant qu'elle se retourne.
                else if (ids[i] != carte.Id) faces[i] = pertes[i] = 0;
                ids[i] = carte.Id;
                if (carte.ToujoursVisible || (nouvelles && carte.Perdue)) faces[i] = 1;

                if (!carte.Perdue) pertes[i] = 0;
                else if (Nuit > 0) continue; // la perte se joue une fois le jour levé
                else if (faces[i] >= 1) pertes[i] = Vers(pertes[i], 1, secondes / Dechirure);
                faces[i] = Vers(faces[i], main.EstVisible(i) ? 1 : 0, secondes / Retournement);
            }
        }

        /// <summary>Remet aussitôt de dos les cartes encore secrètes (nuit, téléphone verrouillé).</summary>
        public void RetournerSansAttendre()
        {
            for (int i = 0; i < faces.Length; i++)
                if (pertes[i] <= 0) faces[i] = 0;
        }

        static float Vers(float valeur, float cible, float pas) =>
            valeur < cible ? Math.Min(cible, valeur + pas) : Math.Max(cible, valeur - pas);
    }
}
