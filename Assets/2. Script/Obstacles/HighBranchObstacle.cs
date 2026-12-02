using TirtaBorneo.Player;

namespace TirtaBorneo.Obstacles
{
    /// <summary>
    /// Overhead flaming branch and smoke barrier. Must be cleared by sliding underneath (+50 pts).
    /// </summary>
    public class HighBranchObstacle : ObstacleBase
    {
        public override ObstacleType Type => ObstacleType.HighBranch;
        public override float MaxFireHP => 0f;
        public override int CleanPassPoints => 50;
        public override bool RequiresExtinguishForCombo => false;

        public override bool DoesHitPlayer(RunnerController player)
        {
            if (!IsSolidHazard || player == null)
            {
                return false;
            }

            return !player.IsSliding;
        }
    }
}
