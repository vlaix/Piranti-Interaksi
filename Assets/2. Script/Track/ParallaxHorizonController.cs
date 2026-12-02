using System.Collections.Generic;
using UnityEngine;
using TirtaBorneo.Managers;

namespace TirtaBorneo.Track
{
    /// <summary>
    /// Scrolls pseudo-3D lane divider dashes, pooled roadside tree props, and subtle wildfire horizon glow.
    /// </summary>
    public class ParallaxHorizonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ObjectPoolManager poolManager;
        [SerializeField] private SpriteRenderer horizonRenderer;
        [SerializeField] private TrackEntity[] laneDashes;

        [Header("Roadside Trees")]
        [SerializeField] private float treeSideLaneOffset = 1.85f;
        [SerializeField] private float treeSpacingZ = 14f;
        [SerializeField] private float sideTreeBaseScale = 0.85f;

        private readonly List<TrackEntity> activeTrees = new List<TrackEntity>(20);
        private float glowPhase;
        private Color baseHorizonColor = Color.white;

        private void Awake()
        {
            if (horizonRenderer != null)
            {
                baseHorizonColor = horizonRenderer.color;
            }
        }

        /// <summary>Assigns environment renderers and lane dash entities from Editor setup.</summary>
        public void ConfigureEnvironment(ObjectPoolManager pool, SpriteRenderer horizon, TrackEntity[] dashes)
        {
            poolManager = pool;
            horizonRenderer = horizon;
            laneDashes = dashes;
            if (horizonRenderer != null)
            {
                baseHorizonColor = horizonRenderer.color;
            }
        }

        /// <summary>Populates initial lane dashes and roadside trees across Z = 0..100.</summary>
        public void InitializeEnvironment()
        {
            ResetEnvironment();

            if (laneDashes != null && laneDashes.Length > 0)
            {
                int pairs = Mathf.Max(1, laneDashes.Length / 2);
                float span = Pseudo3DProjection.MaxSpawnDepth - Pseudo3DProjection.DespawnDepth;
                float step = span / pairs;

                for (int i = 0; i < laneDashes.Length; i++)
                {
                    if (laneDashes[i] == null)
                    {
                        continue;
                    }

                    int pairIdx = i / 2;
                    float lanePos = (i % 2 == 0) ? -0.5f : 0.5f;
                    float z = Pseudo3DProjection.DespawnDepth + pairIdx * step;
                    laneDashes[i].SetLogicalPosition(lanePos, 0f, z);
                }
            }

            if (poolManager != null)
            {
                for (float z = 4f; z <= Pseudo3DProjection.MaxSpawnDepth; z += treeSpacingZ)
                {
                    SpawnTreePair(z);
                }
            }
        }

        /// <summary>Scrolls lane dashes, roadside trees, and wildfire horizon shimmer.</summary>
        public void StepParallax(float dt, float runSpeed)
        {
            float deltaZ = runSpeed * dt;
            float wrapSpan = Pseudo3DProjection.MaxSpawnDepth - Pseudo3DProjection.DespawnDepth;

            if (laneDashes != null)
            {
                for (int i = 0; i < laneDashes.Length; i++)
                {
                    TrackEntity dash = laneDashes[i];
                    if (dash == null)
                    {
                        continue;
                    }

                    dash.ZDepth -= deltaZ;
                    while (dash.ZDepth < Pseudo3DProjection.DespawnDepth)
                    {
                        dash.ZDepth += wrapSpan;
                    }

                    dash.ApplyProjection();
                }
            }

            for (int i = activeTrees.Count - 1; i >= 0; i--)
            {
                TrackEntity tree = activeTrees[i];
                if (tree == null)
                {
                    activeTrees.RemoveAt(i);
                    continue;
                }

                tree.ZDepth -= deltaZ;
                if (tree.ZDepth < Pseudo3DProjection.DespawnDepth)
                {
                    tree.ZDepth += wrapSpan;
                }

                tree.ApplyProjection();
            }

            if (horizonRenderer != null)
            {
                glowPhase += dt * 1.8f;
                float pulse = 0.94f + Mathf.Sin(glowPhase) * 0.06f;
                horizonRenderer.color = new Color(
                    baseHorizonColor.r,
                    baseHorizonColor.g * pulse,
                    baseHorizonColor.b * pulse,
                    baseHorizonColor.a);
            }
        }

        /// <summary>Returns pooled roadside trees back to ObjectPoolManager.</summary>
        public void ResetEnvironment()
        {
            if (poolManager != null)
            {
                for (int i = activeTrees.Count - 1; i >= 0; i--)
                {
                    if (activeTrees[i] != null)
                    {
                        poolManager.ReturnSideTree(activeTrees[i]);
                    }
                }
            }

            activeTrees.Clear();
        }

        private void SpawnTreePair(float z)
        {
            SpawnSingleTree(-treeSideLaneOffset, z);
            SpawnSingleTree(treeSideLaneOffset, z);
        }

        private void SpawnSingleTree(float lanePos, float z)
        {
            TrackEntity tree = poolManager.GetSideTree();
            if (tree == null)
            {
                return;
            }

            float scaleJitter = 1.0f + Mathf.Abs(Mathf.Sin(z * 0.37f + lanePos)) * 0.25f;
            float s = sideTreeBaseScale * scaleJitter;
            float signX = lanePos > 0f ? -1f : 1f;
            tree.BaseScale = new Vector3(signX * s, s, 1f);
            tree.SetLogicalPosition(lanePos, 0f, z);
            activeTrees.Add(tree);
        }
    }
}
