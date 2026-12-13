namespace RogueLikeGame.UI
{
    public enum ManorScene { Salon, Bibliotheque, Crypte }

    public static class ManorScenes
    {
        public static ManorScene SceneFor(int round, int finalRound)
        {
            int current = System.Math.Min(round, finalRound);
            if (current <= 7) return ManorScene.Salon;
            return current <= 14 ? ManorScene.Bibliotheque : ManorScene.Crypte;
        }
    }
}
