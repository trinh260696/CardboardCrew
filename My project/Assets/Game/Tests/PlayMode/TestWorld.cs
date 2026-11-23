using System.Collections.Generic;
using CardboardCrew.Game;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace CardboardCrew.Tests.PlayMode
{
    /// <summary>Builds small throw-away worlds (ground + NavMesh) for PlayMode tests and cleans them up.</summary>
    public sealed class TestWorld
    {
        public const int WallsLayer = 8;
        readonly List<Object> _created = new List<Object>();
        NavMeshSurface _surface;

        public TestWorld(float size = 20f)
        {
            ActorRegistry.ResetAll();
            Time.timeScale = 1f;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
            Track(ground);
            _surface = ground.AddComponent<NavMeshSurface>();
            _surface.collectObjects = CollectObjects.All;
        }

        public GameObject Wall(Vector3 center, Vector3 size)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.layer = WallsLayer;
            wall.transform.position = center;
            wall.transform.localScale = size;
            return Track(wall);
        }

        /// <summary>Call after placing static geometry and before adding agents.</summary>
        public void BakeNavMesh() => _surface.BuildNavMesh();

        public MatchController Match(int targetItems = 5, float timeLimit = 60f)
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.TargetItems = targetItems;
            level.TimeLimitSeconds = timeLimit;
            Track(level);
            var go = Track(new GameObject("Match"));
            var match = go.AddComponent<MatchController>();
            match.Begin(level);
            return match;
        }

        public PlayerController Player(Vector3 position)
        {
            var go = Agent("Player", position);
            go.AddComponent<Hideable>().Kind = CardboardCrew.Core.TargetKind.Player;
            return go.AddComponent<PlayerController>();
        }

        public Hideable NpcBody(Vector3 position)
        {
            var go = Agent("Npc", position);
            var h = go.AddComponent<Hideable>();
            h.Kind = CardboardCrew.Core.TargetKind.Npc;
            return h;
        }

        public HidingSpot Spot(Vector3 position)
        {
            var go = Track(new GameObject("HidingSpot"));
            go.transform.position = position;
            return go.AddComponent<HidingSpot>();
        }

        public Collectible Item(Vector3 position)
        {
            var go = Track(new GameObject("Item"));
            go.transform.position = position;
            return go.AddComponent<Collectible>();
        }

        public GameObject Agent(string name, Vector3 position)
        {
            var go = Track(new GameObject(name));
            go.transform.position = position;
            var agent = go.AddComponent<NavMeshAgent>();
            agent.Warp(position);
            return go;
        }

        public T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }

        public void Dispose()
        {
            foreach (var o in _created) if (o != null) Object.Destroy(o);
            _created.Clear();
            ActorRegistry.ResetAll();
            Time.timeScale = 1f;
        }
    }
}
