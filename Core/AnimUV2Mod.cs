using CitiesHarmony.API;
using ICities;

namespace AnimUV2
{
    public class AnimUV2Mod : IUserMod
    {
        public string Name => "AnimUV2";

        public string Description => "Add high quality 30fps animated textures to buildings or props";

        public void OnEnabled()
        {
            HarmonyHelper.DoOnHarmonyReady(Patcher.PatchAll);
        }

        public void OnDisabled()
        {
            if (HarmonyHelper.IsHarmonyInstalled)
            {
                Patcher.UnpatchAll();
            }
        }
    }
}
