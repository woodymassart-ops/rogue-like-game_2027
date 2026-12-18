using System;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.Data
{
    public static class PrototypeManor
    {
        /// <summary>BALANCE §4. Exemplaires de chaque unité dans la réserve commune, par coût (indice 0 inutilisé).</summary>
        public static IReadOnlyList<int> ReserveCopies { get; } = new[] { 0, 14, 12, 11, 10, 9 };

        public const int RotationSize = 12;
        public static readonly IReadOnlyList<string> Core = Array.AsReadOnly(new[]
        {
            "invite", "fee", "elise", "idole", "nox", "cultiste", "harpie", "tavernier",
            "canon", "simplepaul", "taverniere", "brok", "ricksack", "haraald", "porte",
            "faconneur", "bibliothecaire", "rayat", "ipapip", "thierry"
        });

        public static RunEngine CreateEngine(GameDatabase database, int finalRound = 7, RivalSettings rival = null,
            int hero = 0, int? partner = null)
        {
            if (hero == partner) throw new ArgumentException("Deux héros distincts sont nécessaires.");
            UnitDefinition Principal(int index) => ((UnitData)database.FindById(Heroes.Id(index))).ToDefinition();
            var first = Principal(hero);
            var second = partner.HasValue ? Principal(partner.Value) : null;
            var catalog = database.Entries.OfType<UnitData>().Where(u =>
                (u.Cost > 0 || u.Id == "auron") && u.Id != first.Id && u.Id != second?.Id).Select(u =>
            {
                var set = PrototypeAwakenings.For(u.Id);
                int cost = u.Id == "auron" ? 2 : u.Cost;
                return new CatalogUnit(u.ToDefinition(), cost, ReserveCopies[cost], set?.Awakenings);
            });
            return new RunEngine(catalog, first, second, finalRound: finalRound, rival: rival,
                items: database.Entries.OfType<ItemData>().Select(x => x.ToDefinition()),
                previousCatalog: PreviousCatalog(hero, partner ?? -1), core: Core, rotationSize: RotationSize);
        }

        // Empreintes v13 avant #157, par couple de héros. -1 indique une partie sans partenaire explicite.
        private static (string shortRun, string longRun, string rival) PreviousCatalog(int hero, int partner) =>
            (hero, partner) switch
        {
            (0, -1) => ("+jEiOxb4jpHhLWrmGWIuj6l6rfWzyTGcd9QkoipT1os=", "B5oYSiDOXmsctFNZVlNeRTf1rZE7/IFCW6cM0zW1q5Q=", "gpmk9mt0vyL3p3jU/PQRQk2JrU/MOjE+CavcIYot7hY="),
            (0, 1) => ("GQxfsbTAvFF3hp7zI4ENiSweZhTGjQ89M3ocOj2sYFU=", "qb3d0368/Ol+OFb5N0EXAIKHcP6m9oG3sAIDH6sNmD4=", "iMl1EccRjODN9tLhFYgaQ3N/8qUMCOswlsw3wyz5PSM="),
            (0, 2) => ("pREPkEqxISKdd+UlAbf8cZrw/4pOKV6/w/1FiUHmh6A=", "MHzLbHMceTGicgLO5Y+jdZKYhzLwoYhgXN/cuRepwmo=", "vniD43fCh+LT1TWmmKc4SJrq9Oe+fmwnVvc2RWkwxlo="),
            (0, 3) => ("LCYgadXymXhyDJcO4rS5KiKoL20s3/MCn2NtPNVlxi8=", "/ReFlOdGHYSFSjxWK6n2MOgqYFl5yUsvaO5B+exqtUc=", "TGQgw69ZOgdKbsIghhJX3FSD0jxa4G9zsRhZMDTIImM="),
            (0, 4) => ("SZxlT20rAu9gf8dhwvk5NjWBrgUueMHevqKon/nQLGg=", "Bb5B6kXwpVxh80+CD3ujCnTPjmr7w2UNe9swf3b3DNQ=", "l5TEsT/JXKSyw7/BXmKqNRoue0FXcrQ5dxrsyp13MhE="),
            (0, 5) => ("2pWJvs8MfYJU2MOBTK6alvKy6VEFEzQb8AoeIqe3v+I=", "qfi4eDTl+y2fYaUc24QvbISxoSjwM7dokV55iOPFlIA=", "XzjdtHmaLHAzJGZtZHRokFW6ZY/wiP5+mbILIaC+oTY="),
            (0, 6) => ("G2Pde7c7jGnnYJSqhxNXRZZ705J3SkNzlPEVK0DD0ck=", "C9BqZFjtL2o/T6HTBQnIKNeWHRLoobYcVJKpwEPTG1c=", "NlrJF5XBBjUBM5Q6ig7j1siEs4imcjwK7cPxcucoOMw="),
            (1, -1) => ("9I3Lah9p+1WubSelccfSoGurEBdIqW8LNQEiOrjyPEg=", "xCpPA1TZi8XM7rOShQHb6nRhy9WWgE5u3vXFXUsq9G8=", "/ZOZTYbedy9UYyn5UayQnxq+xXFpis0LnT7GmJfLiQk="),
            (1, 0) => ("BjtfWlbaUd8EtueVU3NGdymI85fC6WzaMmPX8woZGsQ=", "RHqOUqcQgB0D7S/EWI275H9BhKGp4rnipfXEZdhA6v0=", "wfJGrCMZiteASU3RibM/VuzUiHmMQohOw3uXo8vl14Q="),
            (1, 2) => ("Jt5awABrNZZsbk4cIasiOoDhVpQqc4H6Zk8kAvJl5jM=", "oCmgKRfxfo/3Mf5PCwc2TExFDnBUt+PR8bY+LEjJyqI=", "ZfLS6A4/YypnDYruWXU6fECAv5T2GMZBZNhsJPyuAb4="),
            (1, 3) => ("kjThVONffaEs8cNgYWe4Tbj48AegBW1QiGzWcjDay8s=", "y/v0iKry0qOIZb8RN+d26TxYzKquV9TCXFWhKlN1tq4=", "d3OsHcGFf2zS9jbNqhdM+coJ4MSHfHkvPgKmYIkoMF4="),
            (1, 4) => ("0J2MKgGeTDnK3hBowhvfD4wwj4nUmj1l6X5ZqmXK32s=", "tUUgyOU9mhlXYDSeY3LvtaLOj0WBrNR42Rw3Y0F5rjk=", "gbmfX1EDhNzbzRpU5P7VCbLX/IHNmpLXgbfzNzygFVw="),
            (1, 5) => ("9kmeunEOmOFvwfyIwMdkcuQ7LGPULPbDImIDnr8q/no=", "o96oQTVVPrLEVbee3ZFR/mFrM/tTJPn8HnDj1qqXJPc=", "VLbNGxf1OfTiD/Y4ZDmNFlWPRGdXNdGQ8ApD50fHmNU="),
            (1, 6) => ("V8ywnasGiafm0g3V7QG2KvjWwbx0enpKoM/eb/22cks=", "UE2iLhx0Mn/Bk6hv++f76G9GXiL+Z3+bkAl9YR4rO6M=", "A1UXpMhuFTrPkjieAQbReiX8YNJ7mVCXkgE5krmxLEc="),
            (2, -1) => ("c+A06oas+KkdFwzRCgQuWPdTyof0zLVoA7LfyvqFguI=", "wHxWQaI/8c/tgaKqe9tjoW4a8/ChiVAciGnJPsxYZ0k=", "CLyXx98TyOpz+nkzP1oDAtlEAYBXD3ihDpufJd+K7pY="),
            (2, 0) => ("fJchNBKMp/JBnpfiAUYVrvFuNPI7vAv9dw0AH0nCE2Q=", "8zjK5FyOB9tDefd/XLdx+lMXyo1WjuS/7G5jpKSOMfA=", "/BhU+8GnI/MNHdN/RB5TiXBsFRCLahv9dBcQ8mnzoGI="),
            (2, 1) => ("uC6siVvj8mh/e1mU0JzJEMIFI8o/mCGysO6Df7QFh18=", "Ijt/q7+/IedX0dVvo70tzFrkCwtXBc+Xwldu2Gh/THA=", "6Qi5ZFIVmzsOeSkESKInTRzs9vykwblxu+WgT84KbZU="),
            (2, 3) => ("y5Uf5v7NmYncpLMnlzLhedbjRDW3dhOpCbBtEh9Le5Q=", "rp/lDvpoHw1Jwlym8MYoJVLlK3Coc3GiZty5sagqmAU=", "DaXZYBHeB5b+olJuesfeHdM9vjINxnSACInnH1JKtoo="),
            (2, 4) => ("njK7cJaoo8oNT27r1R0qc9LPwkOJKDoC3y/USxf11+c=", "6ZmcjnVJE5FqGNT1AQy5RJoCD9ksEly6Dc1G//oELT0=", "NnkO/4ZmSNRJHIKEVyNdgnnmrs0tYueriC56g10p4PA="),
            (2, 5) => ("q6Y2AY1699q5KYilfq2nwntQPx4qSyAlN+t6XIj+JQ0=", "NdfhkAcIq11zA5AfS5At09QxxjZXgvc7nOU4FsfTl6E=", "MLJNdWEWcLXABV8nBLzj/GxxfeXUM/IMEcOO2yMIClw="),
            (2, 6) => ("7PpBzliiUClaKPLpktzOGGNsI9G36X6L3e+Px/7kkos=", "o4D5Zj/nDQoIkcrmYPY0Qyo29qs5plKoyTOos/Pl4GE=", "8Vst3ApwXeUNKHVOsQV8Cy7uZ+A4XKD/c6zwPcz1gsY="),
            (3, -1) => ("OuDwbKSxHWVT3dvcZdSD+rb94aG7Goy5Ovv/f0PiP9E=", "FSfm6ttlESlc0dT2ciWf951PQMamN4KRGBx+1CTan+g=", "URBRggXqaLZWNzzE8/YzeSveNUaoSKZZ+exxuh1m6MU="),
            (3, 0) => ("uZI639ndGJtWoXQrSRQA/kYEJ3e1RDeQZIi2vqsuvZo=", "iUfMn8ZN23OpLXQNuZxI703AGPf8OrmNUZTioirQi/E=", "hBr9OPgVbIhf5wDZ3SXlQ+qV6d4HLDgWUTm2IqpDirI="),
            (3, 1) => ("HLrugh8zU1lwEZuRgmdEDDxVFU2YZ7fMp8aDgma6N7A=", "NQDFGMTexbobFoQA3x09h34CsREDf29DMLZj3EFthSU=", "PNQhP6uYa86ROgfVQPGpPzUHR8SrIPLMK/fPNmYa6xs="),
            (3, 2) => ("ORzm2KvejCTuOXckc0/GiqaVBRAN+h7yCaKrdfZ2G7U=", "W4s35rANVHTFJVtet0RxswUC5FOTkxeogV5k9XMhUWQ=", "Khh9HO9Zb59IrmoLlQgATINNsBDOXaE1MYs0qdmoh+8="),
            (3, 4) => ("ZQSbayplvG9rqyEByrq3VXm/8dq88CnzMKoyNB0SX6E=", "1Os713rB2xJlqSIKZn9Pq1WgTL3akc+2kJMt3vi4fvs=", "XUTgGRcopolRfZtYW/IbWsWIsd6qhKiUAnHNL2+n4gQ="),
            (3, 5) => ("SZ/YjqiC3YZvRJEpOv2oe79/CGM6I6F3S41oZjLHNx4=", "dgWQSFih0rUUOTOp9rOr5ho+KfQEdxFYyQNR2foZUm8=", "rb+No88boXpmvZqwlZTXiI1bQ6S9EMH2nWznQ1fulBY="),
            (3, 6) => ("ghHxdx4sYfQJGYaCevqgD9wD1epqhq9CQ+QcPMnn1GU=", "zwxKWqh4XQuXLXLwGKlKHVEBvvHewdDpZl9iNuBVgsg=", "uRKnq6uZTdYflo+7Dwg4v3j1VzdLHC/EhX60QeLDq3w="),
            (4, -1) => ("Qwoi5dFzheDIgv3tdRcF5mrnrRtUpEkGI2cPC3EvS/8=", "e7GHVAlJ+Pz2uWP1PgbYZDdTyNUMRNYxGwfvfMh5bhk=", "RDdkxRDfPBk+izvpWUv+0I1wXjGwghxL8QEdf3P9YU8="),
            (4, 0) => ("m9NMROjU08aHFJBkHRI+lwnGqiff1scG04elVbiUGWQ=", "INyS0YbIXTw1UdN7dQnsd02MZhzFWScWFDX5ut7yi8Q=", "7xZcCCZ9FNH2lqdQ6dRMjf8YciATlh78zwTbaOkue2k="),
            (4, 1) => ("9b4OQ3o2Zt4dyahnBfC0JhvbrabsQSKh+Ad9zO/jjYQ=", "BRh4LX4eaEasH8UVs+dADs84DtREtuMJ9vU7PXQ3xY8=", "lSgMiFA0Ove090GzY8CAb5Y466TULnjMRVcMxiR2QOE="),
            (4, 2) => ("U95qgkxTDfGzCEvL8jEQ1RYX0rKLc/ZQq4cFKA1R8Lk=", "wfP6Z5LheMrHRQXqAXybp5n3k3K6kOQcZI/KWY321oI=", "UBrAZEUC6hVSPhS/c2qTfnR+rJyx/bnXD48Ft4nvF3g="),
            (4, 3) => ("ep+ZRJ5zF3/BhieY+IpiPCb6i59J6GIptFmYT832rSE=", "py6vUnehuCLVAWKmFiLPiuulpqkrJdFBED9OwhQ16Wo=", "Rwiw4pa8JWGvdsQlhfifxAjSIH4SMvw4pPcA3a5SjUo="),
            (4, 5) => ("HhQ4Vl7hMgVm9Ua5Rb4heARuUxKAtvXHnILHHl7XEnU=", "3D8VMY0U256g4LiFqr31d0PeP1MKdOC4ghZbdTZSNsg=", "OSeJXqPDrQVR/+91gDTBYDNyMueihxDx/0hB/jVgqKY="),
            (4, 6) => ("rR4kduUUxeSg6kV3DLIPTOTp304wKlYT2K8FkdlyLPc=", "qMBV3h5etiTrdZGu8HYfxERA99aR6uw97EN5/CMi7JA=", "hTmA3s9rlaHpxQUsCrfBeyWo7Hy7bGmNARh6uCPur7s="),
            (5, -1) => ("AvXEhAEHctHmzP/8bKyNvi7PZ0btG/uN+uvk8nMAiQ8=", "J5leZHPNXm/gpIsCpr59A6J5jVDc9yOcgA9jMyfkYoE=", "hEuKW37Skd/eipTnr5z3w84GaysZvtc76hSTJxGyors="),
            (5, 0) => ("+eVdQu771JJTgV68tpFXKlDFlPx6WTzDowB5w/FTnR8=", "3y5IJWRKf4EP3lFa9i/chbz1FzeC1Df0v4YaNH5q6OI=", "BIygZsm/Qt7zYieYSq/LH1uhBPjGqe0mRTytzHJGoMc="),
            (5, 1) => ("KHjMJDjU2r1ho6+y3vOAi9QP8DNwNGVKofK/GCuFYgk=", "quMXSvZRZNV6YXXyOxdi6avSaoUrLsKhWRqY8BU2wig=", "VNVgkaNHPeDfItk58CvhvcaHUUWqu6wSiAUKPFpAclw="),
            (5, 2) => ("CwtNZhWPPTdYmP7+tbLUZt1ZrSObOaJTj0Se2oRrJxE=", "m4Zeq6gKAYKuTd2GZDAut0RzzJMxXv3HMF/q8e/IysM=", "75YSDBnR6h+34SXFg1NGLveHvtjl/hZf9osxGnhz1Wg="),
            (5, 3) => ("6E7V+Ho9g6/mf6TOx+DVIgqGgsEery1oJZGHJab55lY=", "AVjPhX9L4R+7R1zV2JqjVxUTABKFLhhAj67Tfn4qZpM=", "t63NgWR9QQFDkYWI2QB8jfZCHVVzMMdcZT7BatF0q0s="),
            (5, 4) => ("MxHKBUR+aHe3MPecNK8HlgO6yl0fWHMICDlkpt18FGM=", "mtomsKw02S2fbbsb2J5jRG1C7X+YEihca3wFQrhPzjk=", "cYFOO8mERMLMa/SgocvIIp2mp6FXmk/mOz2L27WMgCs="),
            (5, 6) => ("VzPrm8xc/taO8JbdPFA0JSjtLloPCyW4fGNE5Tug4y0=", "tEbJW1W+RjQoLyDCiVNttox9QbBAjT7iZf+JHDRozZs=", "ahfQVh9dKdK+H1uY9BAwn8Pvnkq+LNoKq6X60XLhN40="),
            (6, -1) => ("ATino7yMhmefok7QuPsn7acQ4N6zHlwJXQGyNx0k9t0=", "oGJk36gvQWvZA/pcCRhk/8FYgjauV/5UfTNdjiDOIVI=", "SV8hrN2sYE9+0+9nzQhd/sGIn8GHyONR6TBB5LYsuHA="),
            (6, 0) => ("gWkZbUnsaq9jOm5AYOzjhbDf5Zkrt+LoU6deKdclii8=", "eSWmwJG0nn8ydslFRE4Dyoa278SR8l3mgK1slKnJU5Q=", "SPvKrAYbQ80j9mwvq7WXnQgl06NrtODl2B/JtceNrUY="),
            (6, 1) => ("p6os1OX1BszWZkHVa1a64ddQaS6Ek8pHEodXH7/1wKo=", "3l+BMngKstyFeyPxPdf1TYwUEI9/IO2z90APvhe2/3c=", "qtqdaJ5YXr7A4gvr08FeUanVUtjGRkGpWj6VAe+igq8="),
            (6, 2) => ("g4z92Hs1b8MekQ3mg7YEBJzSFC8qE/08wu5NHwEoAXE=", "7xz6tOrrJKYwznIaPEfI0h9qBVM17V2sqXmy0pkNbiA=", "T7XaSsM9YrVN2brRZQwgjXNbkF9lfUaU4k8IOEj5UL8="),
            (6, 3) => ("rXRt+FVQ3SErZcHmvLOxfEZ5dY3YlBNTkgKhmZVHwUQ=", "iuhIR66PRdB0GCH3oFjjoMPk3uIUtlQtTRtYaix67wQ=", "BQTTJZu6QvW/Ou5CQnDSF37YvT/8xrSzAh0q49VUogI="),
            (6, 4) => ("XYlaAT4+/XvgJuiyl3hCpj8vDbK6C8ITwQydFld7cpY=", "Y331zRBATywmxZfBCgXY48+ptKMRHHG89wTLFI9AJ0U=", "532pOUsl1bpC5EoZgGk5tpi5Efd769KGnJjTqJEEw14="),
            (6, 5) => ("PKU+bid+JsQsmZ5YeveYbUvxEGjxDrl7t89qUqhu0gM=", "4r3RdI84sLWe1Pi4PIiGKz40yefe3tyBoc7vycHuRIQ=", "9kPEktl5GrwgvbGir+l4FfVrPTr14QvY6FNr5VLMubo="),
            _ => default
        };

        public static void AddLongEntries(UnitData warrior, Func<string, UnitData> unit,
            Func<string, SkillData> skill, Func<string, ItemData> item)
        {
            SkillData Ability(string id, string name, SkillTrigger trigger, TargetRule target, params SkillEffectData[] effects)
            {
                var data = skill(id);
                bool defense = trigger == SkillTrigger.SelfHealthAtOrBelow;
                data.Configure(id, name, trigger, target, effects, defense ? (id == "orsolf-def" ? 30 : 20) : 0,
                    defense ? 1 : 0, defense ? 2 : 0, interval: trigger == SkillTrigger.EveryNthAction ? 4 : 0);
                return data;
            }

            SkillData Basic(string id, string name, TargetRule target) =>
                Ability(id + "-off", name, SkillTrigger.EveryTurn, target, new SkillEffectData(EffectKind.Damage, percent: 100));
            SkillData Drain(string id, string name, int damage, int drain, TargetRule target = TargetRule.EnemyHighestMana) =>
                Ability(id + "-ult", name, SkillTrigger.ManaFull, target,
                    new SkillEffectData(EffectKind.Damage, damage), new SkillEffectData(EffectKind.ManaDrain, drain));

            var book = unit("grimoire");
            book.Configure("grimoire", "Grimoire hanté", Race.None, Element.None, 0, BoardRow.Back, 28, 5, 0, 5, 60,
                Basic("grimoire", "Page tranchante", TargetRule.EnemyRanged), ultimate: Drain("grimoire", "Page noire", 6, 30));
            unit("veilleur").Configure("veilleur", "Veilleur des tombes", Race.None, Element.None, 0, BoardRow.Front,
                100, 8, 3, 3, 60, Basic("veilleur", "Hallebarde de veille", TargetRule.EnemyMelee),
                Ability("veilleur-def", "Pierre tombale", SkillTrigger.SelfHealthAtOrBelow, TargetRule.Self,
                    new SkillEffectData(EffectKind.ArmorBuff, 2)));
            unit("orelie").Configure("orelie", "Dame Orélie, archiviste", Race.None, Element.None, 0, BoardRow.Back,
                260, 9, 1, 5, 80, Basic("orelie", "Plume acérée", TargetRule.EnemyRanged),
                Ability("orelie-def", "Les rayonnages s’ouvrent", SkillTrigger.SelfHealthAtOrBelow, TargetRule.Self,
                    new SkillEffectData(EffectKind.Shield, 25), new SkillEffectData(EffectKind.Summon,
                        summonUnit: book, count: 2, placement: SummonPlacement.LeftmostFrontRow)),
                Drain("orelie", "Index interdit", 14, int.MaxValue), 20, manaPerHitTaken: 2,
                phaseTwo: Drain("orelie-phase2", "Index maudit", 18, int.MaxValue));
            var shadow = unit("orsolf-ombre");
            shadow.Configure("orsolf-ombre", "Orsolf, l’Ombre libérée", Race.None, Element.None, 0, BoardRow.Front,
                330, 12, 0, 6, 60, Basic("orsolf-ombre", "Griffe d’ombre", TargetRule.EnemyBackRowFirst),
                ultimate: Drain("orsolf-ombre", "Dernier Silence", 10, 40, TargetRule.EnemyAll),
                startingMana: 30, manaPerHitTaken: 2);
            unit("orsolf").Configure("orsolf", "Orsolf Haukke, le Gisant", Race.None, Element.None, 0, BoardRow.Front,
                520, 11, 3, 3, 90, Basic("orsolf", "Lame du premier duc", TargetRule.EnemyMelee),
                Ability("orsolf-def", "Le Gisant s’éveille", SkillTrigger.SelfHealthAtOrBelow, TargetRule.Self,
                    new SkillEffectData(EffectKind.Shield, 60), new SkillEffectData(EffectKind.AttackBuff, 4, scope: EffectScope.Self)),
                Ability("orsolf-ult", "Procession des Restants", SkillTrigger.ManaFull, TargetRule.Self,
                    new SkillEffectData(EffectKind.Summon, summonUnit: warrior, count: 2, stars: 2)),
                manaPerAttack: 20, manaPerHitTaken: 2,
                periodic: Ability("orsolf-dalle", "Dalle du silence", SkillTrigger.EveryNthAction, TargetRule.EnemyFrontRow,
                    new SkillEffectData(EffectKind.Damage, 8), new SkillEffectData(EffectKind.Stun, 20)),
                onDeath: Ability("orsolf-mort", "L’Ombre libérée", SkillTrigger.OnDeath, TargetRule.Self,
                    new SkillEffectData(EffectKind.Summon, summonUnit: shadow, victory: true)));
            foreach (string id in new[] { "plume", "linceul" }.Concat(ManorItems.EngineIds)) item(id).Configure(ManorItems.Find(id));
        }

        public static GameDatabase WithLongEntries(GameDatabase database, ICollection<ScriptableObject> created)
        {
            bool hasBoss = database.FindById("orsolf") != null;
            bool hasEngines = ManorItems.EngineIds.All(id => database.FindById(id) != null);
            if (hasBoss && hasEngines) return database;
            var entries = database.Entries.ToList();
            T Entry<T>(string id) where T : GameEntry
            {
                var asset = ScriptableObject.CreateInstance<T>();
                created.Add(asset);
                entries.Add(asset);
                return asset;
            }
            if (!hasBoss)
                AddLongEntries((UnitData)database.FindById("guerrier"), Entry<UnitData>, Entry<SkillData>, Entry<ItemData>);
            else
                foreach (string id in ManorItems.EngineIds)
                    if (database.FindById(id) == null) Entry<ItemData>(id).Configure(ManorItems.Find(id));
            var copy = ScriptableObject.CreateInstance<GameDatabase>();
            created.Add(copy);
            copy.Configure(database.Settings, entries);
            return copy;
        }

        public static IEnumerable<(BoardRow row, int column, string id, int stars)> Wave(int round, int players = 1)
            => RunPlan.Long22.Wave(round, players);

        public static IEnumerable<RunEnemy> Enemies(GameDatabase database, int round, int players = 1)
            => RunPlan.Long22.Enemies(id => ((UnitData)database.FindById(id)).ToDefinition(), round, players);
    }
}
