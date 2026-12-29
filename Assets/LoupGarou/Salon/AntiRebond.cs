using System;

namespace LoupGarou.Salon
{
    /// <summary>
    /// Écarte les touchers en double. Dans un navigateur, un seul toucher peut arriver deux fois : le doigt,
    /// puis le clic de souris que le navigateur imite juste après, au même endroit. Sans ce filtre, « + »
    /// compte double, et une carte ou un encart s'ouvre et se referme aussitôt.
    /// </summary>
    public sealed class AntiRebond
    {
        /// <summary>Un toucher qui suit le précédent de moins de ce temps, au même endroit, est un double (secondes).</summary>
        public const float Delai = 0.4f;

        float dernier = float.NegativeInfinity, poseX, poseY, leveX, leveY, rayon;
        bool pose, doubleRecu;

        /// <summary>Le doigt se pose. Renvoie faux si ce toucher est un double, à ignorer.</summary>
        public bool Poser(float secondes, float x, float y, float rayon)
        {
            // Le doigt a pu glisser un peu : le double arrive là où il s'est posé ou là où il s'est levé.
            // Un toucher n'a qu'un double : appuyer vite plusieurs fois de suite sur « + » compte à chaque fois.
            bool pres = Pres(poseX, poseY, x, y, rayon) || Pres(leveX, leveY, x, y, rayon);
            if (!doubleRecu && secondes - dernier < Delai && pres)
            {
                doubleRecu = true;
                return false;
            }
            pose = true;
            doubleRecu = false;
            dernier = secondes;
            poseX = leveX = x;
            poseY = leveY = y;
            this.rayon = rayon;
            return true;
        }

        /// <summary>
        /// Le doigt se lève. Renvoie faux si c'est la fin d'un double. Le délai repart d'ici : après un appui
        /// long, le double n'arrive qu'une fois le doigt levé.
        /// </summary>
        public bool Lever(float secondes, float x, float y)
        {
            if (!pose) return false;
            pose = false;
            dernier = secondes;
            leveX = x;
            leveY = y;
            // Un doigt qui a vraiment glissé a fait défiler la page : le navigateur n'imite alors aucun clic.
            if (!Pres(poseX, poseY, x, y, rayon)) doubleRecu = true;
            return true;
        }

        static bool Pres(float ax, float ay, float bx, float by, float rayon) =>
            Math.Abs(ax - bx) <= rayon && Math.Abs(ay - by) <= rayon;
    }
}
