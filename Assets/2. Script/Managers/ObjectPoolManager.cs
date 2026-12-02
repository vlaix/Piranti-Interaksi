using System.Collections.Generic;
using UnityEngine;
using TirtaBorneo.Obstacles;
using TirtaBorneo.Player;
using TirtaBorneo.Track;

namespace TirtaBorneo.Managers
{
    /// <summary>
    /// Central object pool for obstacles, pickups, water projectiles, roadside trees, and puff VFX.
    /// Eliminates runtime Instantiate/Destroy churn during endless runs.
    /// </summary>
    public class ObjectPoolManager : MonoBehaviour
    {
        private struct ActiveVfx
        {
            public TrackEntity Entity;
            public float Elapsed;
            public float Duration;
            public Vector3 StartScale;
            public Color BaseColor;
        }

        [Header("Obstacle Prefabs")]
        [SerializeField] private BurningTrunkObstacle burningTrunkPrefab;
        [SerializeField] private BurningBushObstacle burningBushPrefab;
        [SerializeField] private LowLogObstacle lowLogPrefab;
        [SerializeField] private HighBranchObstacle highBranchPrefab;

        [Header("Gameplay & Environment Prefabs")]
        [SerializeField] private WaterPickup waterPickupPrefab;
        [SerializeField] private WaterProjectile waterProjectilePrefab;
        [SerializeField] private TrackEntity sideTreePrefab;
        [SerializeField] private TrackEntity steamPuffPrefab;

        [Header("Prewarm Counts")]
        [SerializeField] private int obstaclePoolSize = 10;
        [SerializeField] private int pickupPoolSize = 6;
        [SerializeField] private int projectilePoolSize = 24;
        [SerializeField] private int sideTreePoolSize = 20;
        [SerializeField] private int vfxPoolSize = 18;

        private readonly Dictionary<ObstacleType, Queue<ObstacleBase>> obstaclePools =
            new Dictionary<ObstacleType, Queue<ObstacleBase>>();
        private readonly Queue<WaterPickup> pickupPool = new Queue<WaterPickup>();
        private readonly Queue<WaterProjectile> projectilePool = new Queue<WaterProjectile>();
        private readonly Queue<TrackEntity> sideTreePool = new Queue<TrackEntity>();
        private readonly Queue<TrackEntity> vfxPool = new Queue<TrackEntity>();
        private readonly List<ActiveVfx> activeVfx = new List<ActiveVfx>(24);

        private Transform poolContainerRoot;
        private bool isPrewarmed;

        private void Awake()
        {
            PrewarmAll();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || activeVfx.Count == 0)
            {
                return;
            }

            for (int i = activeVfx.Count - 1; i >= 0; i--)
            {
                ActiveVfx item = activeVfx[i];
                if (item.Entity == null)
                {
                    activeVfx.RemoveAt(i);
                    continue;
                }

                item.Elapsed += dt;
                float t = Mathf.Clamp01(item.Elapsed / item.Duration);

                item.Entity.HeightOffset += dt * 1.4f;
                item.Entity.BaseScale = item.StartScale * Mathf.Lerp(0.75f, 1.55f, t);
                item.Entity.ApplyProjection();

                if (item.Entity.PrimaryRenderer != null)
                {
                    Color c = item.BaseColor;
                    c.a = item.BaseColor.a * (1f - t);
                    item.Entity.PrimaryRenderer.color = c;
                }

                if (t >= 1f)
                {
                    ReturnToQueue(item.Entity, vfxPool);
                    activeVfx.RemoveAt(i);
                }
                else
                {
                    activeVfx[i] = item;
                }
            }
        }

        /// <summary>Pre-instantiates pooled instances for every gameplay and scenery prefab.</summary>
        public void PrewarmAll()
        {
            if (isPrewarmed)
            {
                return;
            }

            EnsureRoot();

            PrewarmObstaclePool(ObstacleType.BurningTrunk, burningTrunkPrefab, obstaclePoolSize);
            PrewarmObstaclePool(ObstacleType.BurningBush, burningBushPrefab, obstaclePoolSize);
            PrewarmObstaclePool(ObstacleType.LowLog, lowLogPrefab, obstaclePoolSize);
            PrewarmObstaclePool(ObstacleType.HighBranch, highBranchPrefab, obstaclePoolSize);

            PrewarmQueue(waterPickupPrefab, pickupPool, pickupPoolSize, "Pool_WaterPickup");
            PrewarmQueue(waterProjectilePrefab, projectilePool, projectilePoolSize, "Pool_WaterProjectile");
            PrewarmQueue(sideTreePrefab, sideTreePool, sideTreePoolSize, "Pool_SideTree");
            PrewarmQueue(steamPuffPrefab, vfxPool, vfxPoolSize, "Pool_SteamPuff");

            isPrewarmed = true;
        }

        /// <summary>Assigns all prefab references cleanly (used during Editor setup).</summary>
        public void ConfigurePrefabs(
            BurningTrunkObstacle trunk,
            BurningBushObstacle bush,
            LowLogObstacle lowLog,
            HighBranchObstacle highBranch,
            WaterPickup pickup,
            WaterProjectile projectile,
            TrackEntity sideTree,
            TrackEntity steamPuff)
        {
            burningTrunkPrefab = trunk;
            burningBushPrefab = bush;
            lowLogPrefab = lowLog;
            highBranchPrefab = highBranch;
            waterPickupPrefab = pickup;
            waterProjectilePrefab = projectile;
            sideTreePrefab = sideTree;
            steamPuffPrefab = steamPuff;
        }

        /// <summary>Retrieves an obstacle of the requested archetype from the pool.</summary>
        public ObstacleBase GetObstacle(ObstacleType type)
        {
            PrewarmAll();
            if (!obstaclePools.TryGetValue(type, out Queue<ObstacleBase> queue))
            {
                queue = new Queue<ObstacleBase>();
                obstaclePools[type] = queue;
            }

            ObstacleBase instance = queue.Count > 0 ? queue.Dequeue() : CreateObstacleInstance(type);
            if (instance != null)
            {
                instance.gameObject.SetActive(true);
            }

            return instance;
        }

        /// <summary>Returns an obstacle back to its archetype pool.</summary>
        public void ReturnObstacle(ObstacleBase obstacle)
        {
            if (obstacle == null)
            {
                return;
            }

            if (!obstaclePools.TryGetValue(obstacle.Type, out Queue<ObstacleBase> queue))
            {
                queue = new Queue<ObstacleBase>();
                obstaclePools[obstacle.Type] = queue;
            }

            ReturnToQueue(obstacle, queue);
        }

        /// <summary>Retrieves a pooled WaterPickup.</summary>
        public WaterPickup GetPickup()
        {
            PrewarmAll();
            return PopOrCreate(waterPickupPrefab, pickupPool);
        }

        /// <summary>Returns a WaterPickup to the pool.</summary>
        public void ReturnPickup(WaterPickup pickup)
        {
            ReturnToQueue(pickup, pickupPool);
        }

        /// <summary>Retrieves a pooled WaterProjectile.</summary>
        public WaterProjectile GetProjectile()
        {
            PrewarmAll();
            return PopOrCreate(waterProjectilePrefab, projectilePool);
        }

        /// <summary>Returns a WaterProjectile to the pool.</summary>
        public void ReturnProjectile(WaterProjectile projectile)
        {
            ReturnToQueue(projectile, projectilePool);
        }

        /// <summary>Retrieves a pooled roadside tree TrackEntity.</summary>
        public TrackEntity GetSideTree()
        {
            PrewarmAll();
            return PopOrCreate(sideTreePrefab, sideTreePool);
        }

        /// <summary>Returns a roadside tree TrackEntity to the pool.</summary>
        public void ReturnSideTree(TrackEntity tree)
        {
            ReturnToQueue(tree, sideTreePool);
        }

        /// <summary>Spawns a pooled steam/water splash puff at the specified logical coordinates.</summary>
        public void SpawnVfxPuff(float lanePos, float heightOffset, float zDepth, Color color, float baseScale = 1.2f)
        {
            PrewarmAll();
            TrackEntity puff = PopOrCreate(steamPuffPrefab, vfxPool);
            if (puff == null)
            {
                return;
            }

            Vector3 startScale = new Vector3(baseScale, baseScale, 1f);
            puff.BaseScale = startScale;
            if (puff.PrimaryRenderer != null)
            {
                puff.PrimaryRenderer.color = color;
            }

            puff.SetLogicalPosition(lanePos, heightOffset, zDepth);

            activeVfx.Add(new ActiveVfx
            {
                Entity = puff,
                Elapsed = 0f,
                Duration = 0.35f,
                StartScale = startScale,
                BaseColor = color
            });
        }

        /// <summary>Immediately clears any active VFX bursts back into the pool.</summary>
        public void ClearActiveVfx()
        {
            for (int i = activeVfx.Count - 1; i >= 0; i--)
            {
                if (activeVfx[i].Entity != null)
                {
                    ReturnToQueue(activeVfx[i].Entity, vfxPool);
                }
            }

            activeVfx.Clear();
        }

        private void EnsureRoot()
        {
            if (poolContainerRoot != null)
            {
                return;
            }

            GameObject rootObj = new GameObject("PooledInstances");
            rootObj.transform.SetParent(transform, false);
            poolContainerRoot = rootObj.transform;
        }

        private void PrewarmObstaclePool(ObstacleType type, ObstacleBase prefab, int count)
        {
            if (!obstaclePools.TryGetValue(type, out Queue<ObstacleBase> queue))
            {
                queue = new Queue<ObstacleBase>();
                obstaclePools[type] = queue;
            }

            if (prefab == null)
            {
                return;
            }

            for (int i = queue.Count; i < count; i++)
            {
                ObstacleBase item = Instantiate(prefab, poolContainerRoot);
                item.gameObject.SetActive(false);
                queue.Enqueue(item);
            }
        }

        private ObstacleBase CreateObstacleInstance(ObstacleType type)
        {
            ObstacleBase prefab = type switch
            {
                ObstacleType.BurningTrunk => burningTrunkPrefab,
                ObstacleType.BurningBush => burningBushPrefab,
                ObstacleType.LowLog => lowLogPrefab,
                ObstacleType.HighBranch => highBranchPrefab,
                _ => null
            };

            if (prefab == null)
            {
                return null;
            }

            EnsureRoot();
            return Instantiate(prefab, poolContainerRoot);
        }

        private void PrewarmQueue<T>(T prefab, Queue<T> queue, int count, string groupName) where T : Component
        {
            if (prefab == null)
            {
                return;
            }

            EnsureRoot();
            for (int i = queue.Count; i < count; i++)
            {
                T item = Instantiate(prefab, poolContainerRoot);
                item.name = $"{groupName}_{i:00}";
                item.gameObject.SetActive(false);
                queue.Enqueue(item);
            }
        }

        private T PopOrCreate<T>(T prefab, Queue<T> queue) where T : Component
        {
            T item = queue.Count > 0 ? queue.Dequeue() : (prefab != null ? Instantiate(prefab, poolContainerRoot) : null);
            if (item != null)
            {
                item.gameObject.SetActive(true);
            }

            return item;
        }

        private void ReturnToQueue<T>(T item, Queue<T> queue) where T : Component
        {
            if (item == null)
            {
                return;
            }

            item.gameObject.SetActive(false);
            if (poolContainerRoot != null && item.transform.parent != poolContainerRoot)
            {
                item.transform.SetParent(poolContainerRoot, false);
            }

            queue.Enqueue(item);
        }
    }
}
