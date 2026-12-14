using System;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private const string CampKey = "Manor.Camp";

        private static CampProfile ReadCamp()
        {
            if (!PlayerPrefs.HasKey(CampKey)) return CampProfile.New();
            try
            {
                var profile = JsonUtility.FromJson<CampProfile>(PlayerPrefs.GetString(CampKey));
                return profile?.Migrate() == true ? profile : null;
            }
            catch (ArgumentException) { return null; }
        }

        private static bool WriteCamp(CampProfile profile)
        {
            try
            {
                PlayerPrefs.SetString(CampKey, JsonUtility.ToJson(profile));
                PlayerPrefs.Save();
                return true;
            }
            catch (PlayerPrefsException) { return false; }
        }

        private void CampReward(VisualElement panel)
        {
            var profile = _shooting ? CampProfile.New() : ReadCamp();
            bool paid = profile != null && profile.Settle(_run.RunId, State);
            if (profile == null || (!_shooting && paid && !WriteCamp(profile)))
            {
                Text(panel, "Archives non versées · profil indisponible", "error");
                return;
            }
            if (!_shooting) ForgetSave();
            string receipt = paid ? $"+{profile.LastGain} Archives" : "Archives déjà versées";
            Text(panel, $"{receipt}   ·   Solde {profile.Archives}", "gold center").name = "campReceipt";
        }

        private static string Caption(CampChoice c) => c switch
        {
            CampChoice.Front => "Avant",
            CampChoice.Back => "Arrière",
            CampChoice.Guard => "Garde",
            CampChoice.Assault => "Assaut",
            CampChoice.Spur => "Éperon",
            CampChoice.Incense => "Encensoir",
            CampChoice.Hourglass => "Sablier",
            _ => "—"
        };

        private void Camp(int tab = 0, CampProfile demo = null, string message = "")
        {
            ClearPage();
            SelectDecor(ManorScene.Salon);
            var panel = KitWindow(_page, "summary camp");
            var p = demo ?? ReadCamp();
            if (p == null)
            {
                Text(panel, "Profil illisible ou version plus récente. Données conservées.", "detail wrap");
                Click(panel, "Retour", Title, "choice");
                return;
            }

            var kit = p.Kit;
            Text(panel, "Campement   ·   Aurun Steinhart", "title center");
            Text(panel, $"{p.Archives} Archives    •    Capacité {kit.Cost} / {CampKit.Capacity}", "gold center");
            var tabs = Box(panel, "row campTabs");
            string[] places = { "Atelier", "Tente", "Chapelle", "Feu" };
            for (int i = 0; i < places.Length; i++)
            {
                int target = i;
                var button = HudControls.ActionButton(places[i], () => Camp(target, demo));
                button.EnableInClassList("selected", tab == i);
                tabs.Add(button);
                if (tab == i) button.schedule.Execute(button.Focus);
            }

            Text(panel, $"Objet {Caption(kit.Tool)}   ·   Talent {Caption(kit.Talent)}   ·   Variante {Caption(kit.Ultimate)}", "detail center wrap");
            void Save()
            {
                bool ok = demo != null || WriteCamp(p);
                Camp(tab, demo, ok ? "" : "Écriture impossible");
            }

            void Offer(CampChoice choice, string effect)
            {
                bool owned = p.Owns(choice);
                int price = p.Price(choice);
                var next = kit;
                bool active = choice == kit.Tool || choice == kit.Talent || choice == kit.Ultimate;
                var value = active ? CampChoice.None : choice;
                if (tab == 0) next.Tool = value;
                if (tab == 1) next.Talent = value;
                if (tab == 2) next.Ultimate = value;
                string action = !owned ? price < 0 ? "Verrouillé" : $"Ouvrir · {price} Archives"
                    : active ? "Retirer" : next.Valid ? "Choisir" : "Capacité dépassée";
                var button = Click(panel, $"{Caption(choice)} · {effect}   /   {action}", () =>
                {
                    if (owned ? p.Select(next) : p.Unlock(choice)) Save();
                }, "choice campOffer");
                button.SetEnabled(owned ? next.Valid : price >= 0 && p.Archives >= price);
            }

            if (tab == 0)
            {
                Text(panel, "Objet commun équipé · 2 points et 1 lueur au départ", "detail center wrap");
                Offer(CampChoice.Spur, "Récupération");
                Offer(CampChoice.Incense, "Mana initial");
                Offer(CampChoice.Hourglass, "Initiative");
            }
            else if (tab == 1)
            {
                Text(panel, "Placement · 1 point. Lien d’essence remplace les 14 dégâts par un objet animé. −10 % de PV pour privilégier un rang libre.", "detail center wrap");
                Offer(CampChoice.Front, "Premier rang");
                Offer(CampChoice.Back, "Second rang");
            }
            else if (tab == 2)
            {
                Text(panel, "Ultime · 1 point. Au lieu de 14 dégâts, un seul objet animé à la fois. Base 20 PV, 5 Atq avant talent.", "detail center wrap");
                Offer(CampChoice.Guard, "22 PV · 3 Atq");
                Offer(CampChoice.Assault, "16 PV · 6 Atq");
            }
            else
            {
                Text(panel, p.Paid.Count == 0 ? "Bienvenue au Domaine" :
                    $"{(p.LastWin ? "Victoire" : "Défaite")}   ·   +{p.LastGain} Archives", "gold center");
                Text(panel, "La préparation s’applique au prochain départ. Une reprise conserve son équipement.", "detail center wrap");
                Click(panel, "Kit d’origine · gratuit", () => { p.Select(default); Save(); }, "choice");
            }
            Text(panel, message == "" ? "Archives partagées avec le catalogue · changement gratuit" : message, "muted center wrap");
            Click(panel, "Retour au menu", Title, "choice");
        }
    }
}
