using System.Collections.Generic;
using UnityEngine;
using TirtaBorneo.Managers;
using TirtaBorneo.Obstacles;
using TirtaBorneo.Player;

namespace TirtaBorneo.Track
{
    /// <summary>
    /// Spawns obstacle patterns and water pickups from ObjectPoolManager while enforcing
    /// Guaranteed Solvable Path fairness rules and dynamic Z-spacing.
    /// </summary>
    public class TrackSpawner : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private ObjectPoolManager poolManager;
        [SerializeField] private DifficultyManager difficultyManager;
        [SerializeField] private PlayerHealth playerHealth;

        [Header("Spawn Timing")]
        [SerializeField] private float firstSpawnDelayZ = 42f;
        [SerializeField] private float pickupCooldownRows = 4f;

        private readonly List<ObstacleBase> activeObstacles = new List<ObstacleBase>(32);
        private readonly List<WaterPickup> activePickups = new List<WaterPickup>(16);

        private float distanceUntilNextRow;
        private int rowsSpawned;
        private int rowsSinceLastPickup;

        /// <summary>All currently active obstacles moving along the track.</summary>
        public IReadOnlyList<ObstacleBase> ActiveObstacles => activeObstacles;

        /// <summary>All currently active water pickups moving along the track.</summary>
        public IReadOnlyList<WaterPickup> ActivePickups => activePickups;

        /// <summary>Moves active obstacles/pickups forward toward the camera and spawns new rows.</summary>
        public void StepSpawner(float dt, float currentRunSpeed)
        {
            float deltaZ = currentRunSpeed * dt;

            for (int i = activeObstacles.Count - 1; i >= 0; i--)
            {
                ObstacleBase obs = activeObstacles[i];
                if (obs == null)
                {
                    activeObstacles.RemoveAt(i);
                    continue;
                }

                obs.ZDepth -= deltaZ;
                obs.TickVisuals(dt);
                obs.ApplyProjection();

                if (obs.ZDepth <= Pseudo3DProjection.DespawnDepth)
                {
                    activeObstacles.RemoveAt(i);
                    poolManager.ReturnObstacle(obs);
                }
            }

            for (int i = activePickups.Count - 1; i >= 0; i--)
            {
                WaterPickup pickup = activePickups[i];
                if (pickup == null)
                {
                    activePickups.RemoveAt(i);
                    continue;
                }

                pickup.ZDepth -= deltaZ;
                pickup.StepVisuals(dt);

                if (pickup.ZDepth <= Pseudo3DProjection.DespawnDepth)
                {
                    activePickups.RemoveAt(i);
                    poolManager.ReturnPickup(pickup);
                }
            }

            distanceUntilNextRow -= deltaZ;
            if (distanceUntilNextRow <= 0f)
            {
                SpawnNextRow(currentRunSpeed);
            }
        }

        /// <summary>Returns an already-collected pickup back to ObjectPoolManager.</summary>
        public void ReturnPickup(WaterPickup pickup)
        {
            if (pickup == null)
            {
                return;
            }

            activePickups.Remove(pickup);
            if (poolManager != null)
            {
                poolManager.ReturnPickup(pickup);
            }
        }

        /// <summary>Clears all active obstacles and pickups back to ObjectPoolManager.</summary>
        public void ResetSpawner()
        {
            if (poolManager != null)
            {
                for (int i = activeObstacles.Count - 1; i >= 0; i--)
                {
                    if (activeObstacles[i] != null)
                    {
                        poolManager.ReturnObstacle(activeObstacles[i]);
                    }
                }

                for (int i = activePickups.Count - 1; i >= 0; i--)
                {
                    if (activePickups[i] != null)
                    {
                        poolManager.ReturnPickup(activePickups[i]);
                    }
                }
            }

            activeObstacles.Clear();
            activePickups.Clear();
            rowsSpawned = 0;
            rowsSinceLastPickup = 0;
            distanceUntilNextRow = firstSpawnDelayZ;
        }

        private void SpawnNextRow(float currentRunSpeed)
        {
            if (poolManager == null)
            {
                return;
            }

            int zone = difficultyManager != null ? difficultyManager.CurrentZone : 1;
            float spawnZ = Pseudo3DProjection.MaxSpawnDepth;

            if (rowsSpawned < 4)
            {
                SpawnIntroRow(rowsSpawned, spawnZ);
            }
            else
            {
                SpawnProceduralRow(zone, spawnZ);
            }

            rowsSpawned++;
            rowsSinceLastPickup++;

            float minZGap = Mathf.Max(14f, currentRunSpeed * 0.62f);
            float zoneBonusGap = zone switch
            {
                1 => Random.Range(6f, 13f),
                2 => Random.Range(2f, 8f),
                _ => Random.Range(0f, 4.5f)
            };

            distanceUntilNextRow = minZGap + zoneBonusGap;
        }

        private void SpawnIntroRow(int index, float spawnZ)
        {
            switch (index)
            {
                case 0:
                    SpawnObstacle(ObstacleType.BurningBush, 0, spawnZ);
                    break;
                case 1:
                    SpawnObstacle(ObstacleType.LowLog, -1, spawnZ);
                    break;
                case 2:
                    SpawnObstacle(ObstacleType.HighBranch, 1, spawnZ);
                    break;
                default:
                    SpawnObstacle(ObstacleType.BurningTrunk, 0, spawnZ);
                    SpawnPickup(-1, spawnZ);
                    break;
            }
        }

        private void SpawnProceduralRow(int zone, float spawnZ)
        {
            int obstacleCount = zone switch
            {
                1 => Random.value < 0.72f ? 1 : 2,
                2 => Random.value < 0.75f ? 2 : 1,
                _ => Random.value < 0.45f ? 3 : 2
            };

            ObstacleType?[] laneAssignments = new ObstacleType?[3];
            int[] laneOrder = { 0, 1, 2 };
            Shuffle(laneOrder);

            int solidTrunkCount = 0;

            for (int i = 0; i < obstacleCount; i++)
            {
                int laneIndex = laneOrder[i];
                ObstacleType chosen = PickObstacleForZone(zone, solidTrunkCount >= 2);
                if (chosen == ObstacleType.BurningTrunk)
                {
                    solidTrunkCount++;
                }

                laneAssignments[laneIndex] = chosen;
            }

            // Guarantee at least one solvable path (empty, extinguishable bush, or vertical clearance).
            if (laneAssignments[0].HasValue && laneAssignments[1].HasValue && laneAssignments[2].HasValue)
            {
                bool allSolidTrunks =
                    laneAssignments[0].Value == ObstacleType.BurningTrunk &&
                    laneAssignments[1].Value == ObstacleType.BurningTrunk &&
                    laneAssignments[2].Value == ObstacleType.BurningTrunk;

                if (allSolidTrunks)
                {
                    laneAssignments[Random.Range(0, 3)] = ObstacleType.BurningBush;
                }
            }

            for (int laneIdx = 0; laneIdx < 3; laneIdx++)
            {
                if (laneAssignments[laneIdx].HasValue)
                {
                    int logicalLane = laneIdx - 1;
                    SpawnObstacle(laneAssignments[laneIdx].Value, logicalLane, spawnZ);
                }
            }

            TrySpawnPickupInOpenLane(laneAssignments, spawnZ);
        }

        private void TrySpawnPickupInOpenLane(ObstacleType?[] laneAssignments, float spawnZ)
        {
            if (rowsSinceLastPickup < pickupCooldownRows)
            {
                return;
            }

            bool lowHp = playerHealth != null && playerHealth.CurrentHealth < playerHealth.MaxHealth;
            float chance = lowHp ? 0.55f : 0.30f;
            if (Random.value > chance)
            {
                return;
            }

            int[] candidates = { 0, 1, 2 };
            Shuffle(candidates);

            for (int i = 0; i < candidates.Length; i++)
            {
                int laneIdx = candidates[i];
                if (!laneAssignments[laneIdx].HasValue || laneAssignments[laneIdx].Value == ObstacleType.BurningBush)
                {
                    SpawnPickup(laneIdx - 1, spawnZ);
                    rowsSinceLastPickup = 0;
                    return;
                }
            }
        }

        private ObstacleType PickObstacleForZone(int zone, bool forbidTrunk)
        {
            float roll = Random.value;
            if (zone == 1)
            {
                if (!forbidTrunk && roll < 0.22f) return ObstacleType.BurningTrunk;
                if (roll < 0.55f) return ObstacleType.BurningBush;
                if (roll < 0.78f) return ObstacleType.LowLog;
                return ObstacleType.HighBranch;
            }

            if (zone == 2)
            {
                if (!forbidTrunk && roll < 0.32f) return ObstacleType.BurningTrunk;
                if (roll < 0.62f) return ObstacleType.BurningBush;
                if (roll < 0.81f) return ObstacleType.LowLog;
                return ObstacleType.HighBranch;
            }

            if (!forbidTrunk && roll < 0.38f) return ObstacleType.BurningTrunk;
            if (roll < 0.64f) return ObstacleType.BurningBush;
            if (roll < 0.82f) return ObstacleType.LowLog;
            return ObstacleType.HighBranch;
        }

        private void SpawnObstacle(ObstacleType type, int lane, float zDepth)
        {
            ObstacleBase obs = poolManager.GetObstacle(type);
            if (obs == null)
            {
                return;
            }

            obs.OnSpawnFromPool(lane, zDepth);
            activeObstacles.Add(obs);
        }

        private void SpawnPickup(int lane, float zDepth)
        {
            WaterPickup pickup = poolManager.GetPickup();
            if (pickup == null)
            {
                return;
            }

            pickup.OnSpawnFromPool(lane, zDepth);
            activePickups.Add(pickup);
        }

        private static void Shuffle(int[] values)
        {
            for (int i = values.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (values[i], values[j]) = (values[j], values[i]);
            }
        }
    }
}
