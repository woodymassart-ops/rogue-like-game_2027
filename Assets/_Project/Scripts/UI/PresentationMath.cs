using System;

namespace RogueLikeGame.UI
{
    public static class PresentationMath
    {
        // Rayon normalisé dans le plan du sol. Le contour du sprite s'efface avant le bord.
        public static float GroundFade(float radius)
        {
            float t = Math.Clamp((1 - radius) / .42f, 0, 1);
            return t * t * (3 - 2 * t);
        }

        public static (float life, float shield, int step) HealthTrack(int health, int maximum, int shield, int width)
        {
            float capacity = Math.Max(1L, Math.Max(maximum, (long)health + shield));
            float pixel = width / capacity;
            return (health * pixel, shield * pixel, capacity > 250 ? 50 : 25);
        }

        public static int Scale(int width, int height, int availableWidth, int availableHeight) =>
            Math.Max(1, Math.Min(availableWidth / Math.Max(1, width), availableHeight / Math.Max(1, height)));

        public static int PortraitScale(int width, int height, int boxWidth, int boxHeight, bool large) =>
            Math.Min(large ? 2 : 1, Scale(width, height, boxWidth, boxHeight));

        public static float IdleScale(float targetHeight, float idleHeight, float poseHeight = 0, float minimum = 0)
        {
            float scale = targetHeight / Math.Max(1f, idleHeight);
            if (poseHeight <= 0) return scale;
            return Math.Clamp(scale, minimum / poseHeight, targetHeight / poseHeight);
        }

        // Texture Unity en ordre ligne par ligne, depuis le bas.
        public static int Feet(int width, int height, Func<int, bool> opaque)
        {
            for (int i = 0; i < width * height; i++)
                if (opaque(i)) return i / width;
            return 0;
        }

        public static bool Shake(bool reduced, bool heavy, bool ultimate) => !reduced && (heavy || ultimate);
        public static bool Flash(bool reduced, bool hit) => !reduced && hit;

        public static float ImpactForce(int damage, int maximum, bool critical, bool dying)
        {
            float ratio = Math.Min(1f, damage / (float)Math.Max(1, maximum));
            float force = ratio < .25f ? 0 : 1 + 6 * ratio;
            return Math.Max(force, dying ? 5 : critical ? 4 : 0);
        }

        public static float HitStop(bool reduced, bool ultimate, bool critical, bool dying, int speed) =>
            reduced ? 0 : (ultimate ? .075f : dying ? .065f : critical ? .05f : 0) / Math.Max(1, speed);

        // Le dernier battement verse le solde, même si le nombre de sons est plafonné.
        public static int CountReward(int total, int beats, float seconds)
        {
            if (beats <= 0 || seconds >= (beats - 1) * .09f) return total;
            if (seconds < 0) return 0;
            return total * (1 + (int)(seconds / .09f)) / beats;
        }

        /// <summary>
        /// Échelle du plateau sur PC (1280×720) : recule légèrement la caméra (+14,9 % de champ) pour dégager les unités
        /// du HUD (boutique, réserve, Prêt) en solo comme en duo, sans recadrer les décors.
        /// </summary>
        public const float DesktopBoardScale = 0.87f;

        /// <summary>Calcule l'emprise d'un rectangle du plateau après mise à l'échelle autour du centre (640, 360).</summary>
        public static (float xMin, float yMin, float xMax, float yMax) ScaleBoardRect(
            float xMin, float yMin, float xMax, float yMax, float scale = DesktopBoardScale,
            float pivotX = 640f, float pivotY = 360f) =>
            (pivotX + (xMin - pivotX) * scale, pivotY + (yMin - pivotY) * scale,
             pivotX + (xMax - pivotX) * scale, pivotY + (yMax - pivotY) * scale);

        /// <summary>
        /// Positionne une bulle d'info compacte centrée au-dessus de la tête d'une unité, en restant dans la zone
        /// visible : bascule sous les pieds si elle touche le haut de l'écran.
        /// </summary>
        public static (float x, float y, bool below) PlaceUnitBubble(
            float anchorCenterX, float headTopY, float feetBottomY,
            float bubbleWidth, float bubbleHeight,
            float safeMinX, float safeMinY, float safeMaxX, float safeMaxY,
            float margin = 8f)
        {
            float maxX = Math.Max(safeMinX, safeMaxX - bubbleWidth);
            float x = Math.Max(safeMinX, Math.Min(anchorCenterX - bubbleWidth * 0.5f, maxX));
            float aboveY = headTopY - bubbleHeight - margin;
            bool below = aboveY < safeMinY;
            float y = below ? feetBottomY + margin : aboveY;
            float maxY = Math.Max(safeMinY, safeMaxY - bubbleHeight);
            y = Math.Max(safeMinY, Math.Min(y, maxY));
            return (x, y, below);
        }

        /// <summary>Extrait la première phrase d'une description de compétence (pour la bulle compacte).</summary>
        public static string FirstSentence(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string trimmed = text.Trim();
            int end = trimmed.Length;
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (c == '\n' || c == '\r') { end = i; break; }
                if ((c == '.' || c == '!' || c == '?') && (i + 1 == trimmed.Length || char.IsWhiteSpace(trimmed[i + 1])))
                {
                    end = i + 1;
                    break;
                }
            }
            return trimmed.Substring(0, end).Trim();
        }

        // --- Rythme du combat (secondes à ×1 ; ×2 et ×4 divisent par la vitesse) ---

        /// <summary>Durée de l'élan : anticipation (0 à 0,3 s) puis frappe ou vol du projectile (jusqu'à 0,6 s).</summary>
        public const float Wind = .6f;
        public const float Opening = .45f, Return = .55f, Settle = .8f;

        // Calage unique à l'ouverture. Une retenue ne remonte jamais l'horloge.
        public static double SecondsPerInstant(double end, float previousSeconds)
        {
            double fixedTime = Opening + Settle + Return;
            double seconds = Math.Max(previousSeconds * .78, Math.Min(previousSeconds * .98, end * .085 + fixedTime));
            return Math.Max(.01, (seconds - fixedTime) / Math.Max(1, end));
        }

        // Intégrale d'une vitesse constante entre deux rampes linéaires.
        public const float WalkRamp = .10f;
        public static float WalkProgress(float elapsed, float duration)
        {
            if (elapsed >= duration) return 1;
            if (elapsed <= 0) return 0;
            float ramp = Math.Min(WalkRamp, duration / 2);
            float left = duration - elapsed;
            float distance = elapsed < ramp ? elapsed * elapsed / (2 * ramp) :
                left < ramp ? duration - ramp - left * left / (2 * ramp) : elapsed - ramp / 2;
            return distance / (duration - ramp);
        }

        public static float WalkLift(float time, bool reduced) =>
            reduced ? 0 : 4 * (float)Math.Abs(Math.Sin(time * 16));

        // La pose de contact commence au marqueur de la planche, même si le pas
        // de lecture franchit l'échéance de plusieurs millisecondes.
        public static float StrikeTime(float age, float wind, float marker, float duration)
        {
            if (marker <= 0 || marker >= duration) return age;
            return age < wind ? age * marker / wind : marker + (age - wind);
        }

        public static float Knockback(float age, float force, bool reduced)
        {
            float t = Math.Max(0, 1 - age / .22f);
            return reduced ? 0 : (6 + Math.Min(10, force * 2)) * t * t;
        }

        public static bool ExcessOverlap(float ratio, float duration) => ratio > .25f && duration > .3f;

        /// <summary>Durée d'une étape du replay : élan, impact (plus long pour une Ultime) ou simple mise à jour.</summary>
        public static float StepSeconds(bool casting, bool impact, bool ultimate) =>
            casting ? Wind : impact ? (ultimate ? .75f : .5f) : .36f;

        /// <summary>Cut-in d'Ultime en temps réel : 0,8 s à ×1, 0,4 s à ×2, absent à ×4 et en effets réduits.</summary>
        public static float CutInSeconds(int speed, bool reduced) =>
            reduced || speed >= 4 ? 0 : speed >= 2 ? .4f : .8f;

        /// <summary>
        /// Part de la distance vers la cible parcourue par l'attaquant à l'instant t de l'action (négatif = recul
        /// d'anticipation). Mêlée : recul, ruée jusqu'à mi-chemin à la fin de l'élan, retour pendant l'impact.
        /// Distance : léger recul puis petit coup de rein au lâcher du projectile.
        /// </summary>
        public static float Lunge(float t, bool melee)
        {
            if (t <= 0) return 0;
            if (melee)
            {
                if (t < .3f) return -.08f * EaseOut(t / .3f);
                if (t < Wind) { float u = (t - .3f) / .3f; return -.08f + .58f * u * u; }
                if (t < Wind + .25f) { float u = (t - Wind) / .25f; return .5f * (1 - u) * (1 - u); }
                return 0;
            }
            if (t < .25f) return -.05f * EaseOut(t / .25f);
            if (t < .32f) return -.05f + .09f * (t - .25f) / .07f;
            if (t < .5f) return .04f * (1 - (t - .32f) / .18f);
            return 0;
        }

        /// <summary>Avancement du projectile (0 au lâcher, 1 à l'impact) ; négatif avant le lâcher ou après l'impact.</summary>
        public static float Flight(float t)
        {
            if (t < .25f || t >= Wind) return -1;
            float u = (t - .25f) / (Wind - .25f);
            return u * u * (3 - 2 * u) * .3f + u * .7f;
        }

        /// <summary>Opacité du trait de visée : apparaît au début de l'élan et s'efface à l'impact.</summary>
        public static float AimAlpha(float t) =>
            t < 0 || t >= Wind ? 0 : t < .1f ? t / .1f : t < .5f ? 1 : (Wind - t) / .1f;

        /// <summary>Souffle de la zone d'une Ultime après l'impact : 0 au contact, 1 à la fin ; négatif hors fenêtre.</summary>
        public static float Blast(float t) => t < Wind || t >= Wind + .7f ? -1 : (t - Wind) / .7f;

        private static float EaseOut(float u) => 1 - (1 - u) * (1 - u);
    }
}
