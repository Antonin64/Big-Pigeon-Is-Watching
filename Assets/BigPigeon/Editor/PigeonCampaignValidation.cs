#if UNITY_EDITOR
namespace BigPigeon
{
    public static class PigeonCampaignValidation
    {
        public static string Run(int cameraMode=0){return BehaviorCampaignValidation.Run(cameraMode);}
    }
}
#endif

