using System;

namespace LoupGarou.Salon
{
    /// <summary>
    /// Écarte les touchers en double. Un seul toucher sur le téléphone peut arriver deux fois : le doigt,
    /// puis le clic de souris que le navigateur imite juste après, au même endroit. Sans ce filtre, la
    /// carte commence à se retourner et se recache aussitôt.
    /// </summary>
    public sealed class AntiRebond
    {
        /// <summary>Un toucher qui suit le précédent de moins de ce temps, au même endroit, est un double (secondes).</summary>
        public const float Delai = 0.4f;

        float fin = float.NegativeInfinity, poseX, poseY, leveX, leveY;
        bool ecarte;

        /// <summary>Le doigt se pose. Renvoie faux si ce toucher est un double, à ignorer.</summary>
        public bool Poser(float secondes, float x, float y, float rayon)
        {
            // Le doigt a pu glisser : le double peut arriver là où il s'est posé ou là où il s'est levé.
            bool Pres(float px, float py) => Math.Abs(px - x) <= rayon && Math.Abs(py - y) <= rayon;
            ecarte = secondes - fin < Delai && (Pres(poseX, poseY) || Pres(leveX, leveY));
            if (ecarte) return false;
            fin = secondes;
            poseX = leveX = x;
            poseY = leveY = y;
            return true;
        }

        /// <summary>
        /// Le doigt se lève. Le double arrive après ce moment, même si l'appui a été long. Un double ne
        /// prolonge pas l'attente : retoucher la carte finit toujours par marcher.
        /// </summary>
        public bool Lever(float secondes, float x, float y)
        {
            if (ecarte) return false;
            fin = secondes;
            leveX = x;
            leveY = y;
            return true;
        }
    }
}
