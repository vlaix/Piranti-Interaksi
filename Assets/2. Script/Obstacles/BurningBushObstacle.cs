using TirtaBorneo.Player;

namespace TirtaBorneo.Obstacles
{
    /// <summary>
    /// Flame barrier bush (60 FireHP). Extinguishing completely removes collision so the player
    /// can run straight through the cleared lane (+150 pts + combo).
    /// </summary>
    public class BurningBushObstacle : ObstacleBase
    {
        public override ObstacleType Type => ObstacleType.BurningBush;
        public override float MaxFireHP => 60f;
        public override int ExtinguishPoints => 150;
        public override bool RequiresExtinguishForCombo => true;

        public override bool DoesHitPlayer(RunnerController player)
        {
            return IsSolidHazard;
        }

        protected override void OnFireExtinguished()
        {
            base.OnFireExtinguished();
            IsSolidHazard = false;

            if (PrimaryRenderer != null)
            {
                PrimaryRenderer.enabled = false;
            }
        }
    }
}
