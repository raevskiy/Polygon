namespace KopliSoft.SceneControl
{
    /// <summary>
    /// Which edition of the game this build is. The demo is the full game with the scripting define symbol
    /// POLYGON_DEMO (menu Polygon → Demo Build); content asks ink's is_demo(). Not saved: a demo save loaded into
    /// the full game plays as the full game.
    /// </summary>
    public static class GameEdition
    {
        public const string DemoDefine = "POLYGON_DEMO";

#if POLYGON_DEMO
        public const bool IsDemo = true;
#else
        public const bool IsDemo = false;
#endif
    }
}
