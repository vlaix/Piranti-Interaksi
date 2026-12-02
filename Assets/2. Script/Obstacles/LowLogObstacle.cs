using TirtaBorneo.Player;

namespace TirtaBorneo.Obstacles
{
    /// <summary>
    /// Low fallen log with optional embers (40 FireHP). Must be jumped over;
    /// extinguishing its embers grants +75 bonus points.
    /// </summary>
    public class LowLogObstacle : ObstacleBase
    {
        public override ObstacleType Type => ObstacleType.LowLog;
        public override float MaxFireHP => 40f;
        public override int ExtinguishPoints => 75;
        public override bool RequiresExtinguishForCombo => false;

        public override bool DoesHitPlayer(RunnerController player)
        {
            if (!IsSolidHazard || player == null)
            {
                return false;
            }

            return !player.CanClearLowLog;
        }
    }
}
