using TirtaBorneo.Player;

namespace TirtaBorneo.Obstacles
{
    /// <summary>
    /// Full-lane burning ulin trunk (100 FireHP). Extinguishing its crown fire awards +300 pts
    /// and combo, while the solid trunk remains hazardous and must still be dodged sideways.
    /// </summary>
    public class BurningTrunkObstacle : ObstacleBase
    {
        public override ObstacleType Type => ObstacleType.BurningTrunk;
        public override float MaxFireHP => 100f;
        public override int ExtinguishPoints => 300;
        public override bool RequiresExtinguishForCombo => true;

        public override bool DoesHitPlayer(RunnerController player)
        {
            return IsSolidHazard;
        }
    }
}
