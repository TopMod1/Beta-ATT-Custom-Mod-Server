using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using Alta.Chunks;
using Alta.Networking;
using Alta.Networking.Servers;
using ATT.Saving;
using MelonLoader;
using UnityEngine;

namespace ATTCustomMod.Server
{
    internal static class HouseBuilder
    {
        internal const int MaximumHouses = 24;
        private const int MaximumPlannedPieces = 3600;
        private const int PiecesPerTick = 1;
        private const int ChecksPerTick = 24;
        private const float TickInterval = 0.15f;
        private const float IdleInterval = 2f;
        private const float EmptyInterval = 5f;
        private const float UnloadedRetryInterval = 5f;
        private const float AuditInterval = 45f;
        private static readonly Regex ValidName = new Regex("^[a-zA-Z0-9_-]{1,40}$");
        private static readonly Dictionary<string, PlacedHouse> Houses =
            new Dictionary<string, PlacedHouse>(StringComparer.OrdinalIgnoreCase);
        private static INetworkScene scene;
        private static ServerHandler worldServer;
        private static string storagePath;
        private static string storageError;
        private static float nextTick;
        private static readonly Dictionary<(uint Hash, string Layer), NetworkPrefab> Prefabs =
            new Dictionary<(uint Hash, string Layer), NetworkPrefab>();
        private static int nextHouse;
        private static bool shuttingDown;

        internal sealed class PlacedHouse
        {
            public readonly string Name;
            public readonly Vector3 Origin;
            public readonly float Yaw;
            public readonly Quaternion Rotation;
            public readonly NetworkEntity[] Pieces;
            private readonly Vector3[] positions;
            private readonly LocationChunk[] chunks;
            private readonly float[] chunkRetryTimes;
            private readonly Queue<int> pending = new Queue<int>();
            private readonly bool[] queued;
            private readonly HashSet<LocationChunk> waitingChunks = new HashSet<LocationChunk>();
            private bool unresolvedChunk;
            private bool waitingForChunks;
            private float nextChunkRefresh;
            public readonly BuildingDesign Design;
            public readonly HashSet<int> RemovedDecorations = new HashSet<int>();
            public readonly HashSet<int> SkippedDecorations = new HashSet<int>();
            public bool Legacy => Design == null;
            public bool Deleting;
            public string Failure;
            public int NextPiece;
            public float NextScanTime;
            public int BlockedChecks;
            public int AuditIndex;
            public float NextAuditTime;
            public int PendingCount => pending.Count;

            public PlacedHouse(string name, Vector3 origin, float yaw, BuildingDesign design)
            {
                Name = name;
                Origin = origin;
                Yaw = yaw;
                float halfYaw = yaw * (float)Math.PI / 360f;
                Rotation = new Quaternion(0f, (float)Math.Sin(halfYaw), 0f, (float)Math.Cos(halfYaw));
                Design = design;
                Pieces = new NetworkEntity[design == null ? 0 : design.Pieces.Length];
                positions = new Vector3[Pieces.Length];
                chunks = new LocationChunk[Pieces.Length];
                chunkRetryTimes = new float[Pieces.Length];
                queued = new bool[Pieces.Length];
                for (int i = 0; i < Pieces.Length; i++)
                {
                    positions[i] = Origin + Rotation * design.Pieces[i].Offset;
                    QueuePiece(i);
                }
            }

            public Vector3 Position(int index) => positions[index];
            public Quaternion PieceRotation(int index) => Rotation * Design.Pieces[index].Rotation;

            public bool NeedsPiece(int index) => !Design.Pieces[index].Disabled &&
                !RemovedDecorations.Contains(index) && !SkippedDecorations.Contains(index) && !IsAlive(Pieces[index]);

            public void QueuePiece(int index)
            {
                if (queued[index] || !NeedsPiece(index)) return;
                queued[index] = true;
                pending.Enqueue(index);
            }

            public int TakePending()
            {
                int index = pending.Dequeue();
                queued[index] = false;
                return index;
            }

            public bool PendingReady(float now)
            {
                if (PendingCount == 0 || now < NextScanTime) return false;
                if (!waitingForChunks) return true;
                // For an unloaded district, check each distinct chunk rather than hundreds of pieces.
                if (!unresolvedChunk && now < nextChunkRefresh &&
                    !waitingChunks.Any(chunk => chunk == null || chunk.IsFullyLoaded))
                {
                    NextScanTime = now + UnloadedRetryInterval;
                    return false;
                }
                ResetBlockedChecks();
                return true;
            }

            public void MarkBlocked(LocationChunk chunk, float now)
            {
                if (chunk == null) unresolvedChunk = true;
                else waitingChunks.Add(chunk);
                if (++BlockedChecks < PendingCount) return;
                BlockedChecks = 0;
                waitingForChunks = true;
                nextChunkRefresh = now + 30f;
                NextScanTime = now + UnloadedRetryInterval;
            }

            public void ResetBlockedChecks()
            {
                BlockedChecks = 0;
                waitingChunks.Clear();
                unresolvedChunk = false;
                waitingForChunks = false;
                NextScanTime = 0f;
            }

            public bool TryLoadedChunk(int index, float now, out LocationChunk chunk)
            {
                chunk = chunks[index];
                if (chunk != null && chunk.IsFullyLoaded && now < chunkRetryTimes[index]) return true;
                if (now < chunkRetryTimes[index]) return false;
                chunk = LocationChunkHelper.GetBestContaining(positions[index]);
                chunks[index] = chunk;
                chunkRetryTimes[index] = now + (chunk == null ? UnloadedRetryInterval : 30f);
                return chunk != null && chunk.IsFullyLoaded;
            }
        }

        private static bool IsRunningServer => NetworkSceneManager.IsServer &&
            NetworkSceneManager.Current != null && ServerHandler.Current != null &&
            !ServerHandler.Current.IsDummyLocalServer;

        private static int ResolveServerId(ServerHandler handler)
        {
            if (NetworkSceneManager.IsLocalTest) return 0;

            // Dedicated servers may never populate JoinedServerInfo.Current.
            var serverInfo = handler?.ServerApiAccess?.ServerInfo;
            if (serverInfo != null) return Math.Max(0, serverInfo.Identifier);

            return Math.Max(0, JoinedServerInfo.Current?.Identifier ?? 0);
        }

        private static string ResolveStoragePath(ServerHandler handler)
        {
            // Local Tavern servers can have ID -1 while still owning a real, persistent save directory.
            return HouseStorage.ForWorld(ResolveServerId(handler), handler?.SaveUtility?.SaveFolder?.Path);
        }

        private static bool PrepareWorld()
        {
            var currentScene = NetworkSceneManager.Current;
            var currentServer = ServerHandler.Current;
            if (!NetworkSceneManager.IsServer || currentScene == null || currentServer == null || currentServer.IsDummyLocalServer)
                return false;

            bool sameWorld = ReferenceEquals(scene, currentScene) && ReferenceEquals(worldServer, currentServer);

            // Preserve owned prefab references even if the server ID appears late or changes.
            // An empty session can safely adopt a newly available stable ID.
            if (sameWorld && (storagePath != null || Houses.Count != 0 || storageError != null))
                return true;

            string resolvedPath = ResolveStoragePath(currentServer);
            if (sameWorld && string.Equals(storagePath, resolvedPath, StringComparison.OrdinalIgnoreCase)) return true;

            Houses.Clear();
            scene = currentScene;
            worldServer = currentServer;
            storagePath = resolvedPath;
            storageError = null;
            nextTick = 0f;
            nextHouse = 0;
            shuttingDown = false;
            Prefabs.Clear();
            try
            {
                foreach (var house in HouseStorage.Load(storagePath))
                    Houses.Add(house.Name, house);
            }
            catch (Exception error)
            {
                Houses.Clear();
                storageError = "Could not read house storage: " + error.Message;
                MelonLogger.Error(storageError);
            }
            return true;
        }

        public static string Paste(string playerName, string designId, string name)
        {
            if (!PrepareWorld()) return "A running server is required.";
            if (storageError != null) return storageError;
            if (!IsValidName(name)) return "Use a house name of 1-40 letters, numbers, underscores or hyphens.";
            if (Houses.ContainsKey(name)) return $"A house named '{name}' already exists.";
            if (Houses.Count >= MaximumHouses) return $"Limit reached: {MaximumHouses} named houses.";
            BuildingDesign design = BuildingBlueprints.Find(designId);
            if (design == null) return $"Unknown design '{designId}'. Use attbuild designs to see the list.";
            if (Houses.Values.Sum(existing => existing.Design?.ActivePieceCount ?? 0) + design.ActivePieceCount > MaximumPlannedPieces)
                return $"The server building budget is {MaximumPlannedPieces} prefab pieces. Delete another building first.";

            var player = Player.GetPlayer(playerName);
            if (player == null || player.PlayerController == null || player.PlayerController.Head == null)
                return $"Online player '{playerName}' not found.";

            foreach (var piece in design.Pieces)
                if (!piece.Disabled && (!piece.Decoration || piece.PrefabHash == BuildingBlueprints.GreenCrystal) &&
                    !TryGetPrefab(piece, out _, out string prefabError)) return prefabError;

            Transform head = player.PlayerController.Head;
            Vector3 forward = head.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) return "Look straight ahead before pasting a house.";
            forward.Normalize();
            Vector3 origin = head.position + forward * design.PasteDistance;
            Quaternion rotation = Quaternion.LookRotation(-forward);

            if (!TryGround(origin, out float ground)) return "No ground found in front of the player.";
            origin.y = ground;
            foreach (SiteArea area in design.Site)
            {
                // Sample the footprint's corners, midpoints and centre for large buildings and approaches.
                foreach (float x in new[] { -0.9f, 0f, 0.9f })
                foreach (float z in new[] { -0.9f, 0f, 0.9f })
                {
                    Vector3 sample = origin + rotation * new Vector3(area.Center.x + area.HalfExtents.x * x,
                        0f, area.Center.z + area.HalfExtents.z * z);
                    if (!TryGround(sample, out float sampleGround) || Mathf.Abs(sampleGround - ground) > 0.35f)
                        return $"Choose a flatter, open area for the {design.Id}.";
                }
                if (Physics.CheckBox(origin + rotation * area.Center, area.HalfExtents, rotation,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    return "The building area is obstructed. Choose an open site.";
            }

            foreach (var existing in Houses.Values)
            {
                if (existing.Legacy) continue;
                if (SitesOverlap(design, origin, rotation, existing))
                    return $"The placement is too close to '{existing.Name}'.";
            }

            var house = new PlacedHouse(name, origin, rotation.eulerAngles.y, design);
            float now = Time.realtimeSinceStartup;
            for (int i = 0; i < house.Pieces.Length; i++)
                if (!design.Pieces[i].Disabled && !house.TryLoadedChunk(i, now, out _))
                    return $"Part of the {design.Id} lies outside loaded world chunks. Move to an open site.";

            Houses.Add(name, house);
            if (!TrySave(out string saveError))
            {
                Houses.Remove(name);
                return saveError;
            }
            nextTick = 0f;
            return $"Queued '{name}' ({design.Id}, {design.ActivePieceCount} native ATT prefabs). " +
                (storagePath != null ? "Placement saved." : "This server's save directory is unavailable; placement is session-only.");
        }

        public static string Delete(string name)
        {
            if (!PrepareWorld()) return "A running server is required.";
            if (storageError != null) return storageError;
            if (name == null || !Houses.TryGetValue(name, out PlacedHouse house)) return "House not found.";
            if (house.Deleting)
            {
                if (house.Failure == null) return $"'{house.Name}' is already being deleted.";
                house.Failure = null;
                house.NextPiece = 0;
                house.NextScanTime = 0f;
                nextTick = 0f;
                return $"Retrying removal of '{house.Name}'.";
            }

            house.Deleting = true;
            if (!TrySave(out string saveError))
            {
                house.Deleting = false;
                return saveError;
            }
            house.Failure = null;
            house.NextPiece = 0;
            house.NextScanTime = 0f;
            nextTick = 0f;
            if (house.Legacy)
            {
                Houses.Remove(house.Name);
                return $"Removed old cube-house record '{house.Name}'. You can paste a new building now.";
            }
            return $"Queued removal of '{house.Name}'. Only its own prefab instances will be destroyed.";
        }

        public static string List()
        {
            if (!PrepareWorld()) return "A running server is required.";
            if (storageError != null) return storageError;
            if (Houses.Count == 0) return "No named houses.";
            return string.Join("\n", Houses.Values.Select(house =>
                $"{house.Name} ({house.Design?.Id ?? "legacy"}{(house.Design?.Revision == 1 ? " classic" : "")}): " +
                $"{(house.Legacy ? "old cube design (delete and re-paste)" : house.Deleting ? "deleting" : house.Failure ?? "active")} " +
                $"({house.Pieces.Count(IsAlive)}/{Enumerable.Range(0, house.Pieces.Length).Count(index => !house.Design.Pieces[index].Disabled && !house.RemovedDecorations.Contains(index) && !house.SkippedDecorations.Contains(index))} loaded)" +
                (house.RemovedDecorations.Count + house.SkippedDecorations.Count > 0 ?
                    $"; {house.RemovedDecorations.Count} removed, {house.SkippedDecorations.Count} unavailable decorations" : "")));
        }

        internal static bool IsValidName(string name) => name != null && ValidName.IsMatch(name);

        private static bool SitesOverlap(BuildingDesign design, Vector3 origin, Quaternion rotation, PlacedHouse existing)
        {
            Vector3 aX = rotation * Vector3.right;
            Vector3 aZ = rotation * Vector3.forward;
            Vector3 bX = existing.Rotation * Vector3.right;
            Vector3 bZ = existing.Rotation * Vector3.forward;
            Vector3[] axes = { aX, aZ, bX, bZ };
            foreach (SiteArea a in design.Site)
            foreach (SiteArea b in existing.Design.Site)
            {
                Vector3 offset = existing.Origin + existing.Rotation * b.Center - origin - rotation * a.Center;
                bool separated = false;
                foreach (Vector3 axis in axes)
                {
                    float radiusA = a.HalfExtents.x * Mathf.Abs(Vector3.Dot(aX, axis)) + a.HalfExtents.z * Mathf.Abs(Vector3.Dot(aZ, axis));
                    float radiusB = b.HalfExtents.x * Mathf.Abs(Vector3.Dot(bX, axis)) + b.HalfExtents.z * Mathf.Abs(Vector3.Dot(bZ, axis));
                    if (Mathf.Abs(Vector3.Dot(offset, axis)) >= radiusA + radiusB + 0.3f)
                    {
                        separated = true;
                        break;
                    }
                }
                if (!separated) return true;
            }
            return false;
        }

        private static bool TryGround(Vector3 position, out float ground)
        {
            ground = 0f;
            int groundLayers = LayerMask.GetMask("Terrain", "Ground", "GroundOverlay");
            if (!Physics.Raycast(position + Vector3.up * 2f, Vector3.down, out RaycastHit hit,
                8f, groundLayers, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.8f) return false;
            ground = hit.point.y;
            return true;
        }

        private static bool TryGetPrefab(BuildingPiece piece, out NetworkPrefab prefab, out string error)
        {
            var key = (piece.PrefabHash, piece.CollisionLayer);
            if (Prefabs.TryGetValue(key, out prefab) && prefab != null)
            {
                error = null;
                return true;
            }
            prefab = PrefabManager.GetPrefab(piece.PrefabHash);
            error = piece.CollisionLayer == null ? $"Native decoration {piece.PrefabHash} is unavailable." :
                $"Native prefab {piece.PrefabHash} is missing or lacks a solid {piece.CollisionLayer} collider in this game build.";
            if (prefab == null || !prefab.CanBeSpawnedThroughCommand || prefab.IsServerOnly) return false;
            if (piece.CollisionLayer != null && !HasSolidCollider(prefab, piece.CollisionLayer, true)) return false;
            Prefabs[key] = prefab;
            error = null;
            return true;
        }

        private static bool HasSolidCollider(Component root, string layerName, bool includeInactive)
        {
            int layer = LayerMask.NameToLayer(layerName);
            return layer >= 0 && root.GetComponentsInChildren<Collider>(includeInactive).Any(collider =>
                collider.enabled && !collider.isTrigger && collider.gameObject.layer == layer);
        }

        private static bool TrySave(out string error)
        {
            try
            {
                HouseStorage.Save(storagePath, Houses.Values.Where(house => !house.Deleting));
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save house placement: " + exception.Message;
                MelonLogger.Error(error);
                return false;
            }
        }

        public static void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (now < nextTick) return;
            // Empty worlds and quiet placements need no frame-by-frame chunk or entity sweeps.
            nextTick = now + IdleInterval;
            if (!PrepareWorld() || storageError != null || Houses.Count == 0)
            {
                nextTick = now + EmptyInterval;
                return;
            }

            bool active = false;
            bool audit = false;
            foreach (PlacedHouse house in Houses.Values)
            {
                if (house.Legacy || house.Failure != null) continue;
                if (house.Deleting || house.PendingReady(now))
                    active = true;
                else if (house.PendingCount == 0 && now >= house.NextAuditTime)
                    audit = true;
            }
            if (!active && !audit) return;
            if (active) nextTick = now + TickInterval;

            var timer = Stopwatch.StartNew();
            int operations = 0;
            var houses = Houses.Values.ToArray();
            for (int check = 0; check < ChecksPerTick; check++)
            {
                if (operations >= PiecesPerTick || timer.ElapsedMilliseconds >= 3) return;
                PlacedHouse house = houses[nextHouse % houses.Length];
                nextHouse = (nextHouse + 1) % houses.Length;
                if (house.Legacy || house.Failure != null) continue;
                if (house.Deleting)
                {
                    int index = house.NextPiece;
                    house.NextPiece = (index + 1) % house.Pieces.Length;
                    NetworkEntity entity = house.Pieces[index];
                    if (IsAlive(entity))
                    {
                        try
                        {
                            entity.SceneDestroy();
                            operations++;
                        }
                        catch (Exception exception) { Fail(house, exception.Message); }
                    }
                    // A single completed sweep verifies removal; avoid a whole-array scan for every piece.
                    if (house.NextPiece == 0 && house.Failure == null && !house.Pieces.Any(IsAlive))
                    {
                        Houses.Remove(house.Name);
                        return;
                    }
                    continue;
                }
                // The destruction callback normally queues missing pieces immediately. A slow,
                // bounded audit catches unusual unloads that do not deliver that callback.
                if (house.PendingCount == 0)
                {
                    if (now < house.NextAuditTime) continue;
                    int index = house.AuditIndex;
                    house.AuditIndex = (index + 1) % house.Pieces.Length;
                    house.QueuePiece(index);
                    if (house.AuditIndex == 0) house.NextAuditTime = now + AuditInterval;
                    continue;
                }
                if (!house.PendingReady(now)) continue;
                int pendingIndex = house.TakePending();
                if (house.PendingCount == 0) house.NextAuditTime = now + AuditInterval;
                if (!house.NeedsPiece(pendingIndex)) continue;
                BuildingPiece piece = house.Design.Pieces[pendingIndex];
                try
                {
                    if (!house.TryLoadedChunk(pendingIndex, now, out LocationChunk chunk))
                    {
                        house.QueuePiece(pendingIndex);
                        house.MarkBlocked(chunk, now);
                        continue;
                    }
                    house.ResetBlockedChecks();
                    if (!TryGetPrefab(piece, out NetworkPrefab prefab, out string prefabError))
                    {
                        if (piece.Decoration) SkipDecoration(house, pendingIndex, prefabError);
                        else Fail(house, prefabError);
                        continue;
                    }
                    operations++;
                    // Assign the newly created instance before chunking so failures remain tracked.
                    NetworkEntity result = SpawnHelper.Spawn(prefab, SpawnData.DontGenerate, chunk, spawned =>
                        {
                            house.Pieces[pendingIndex] = spawned;
                            spawned.Prefab.SaveMode = SaveMode.Ignore;
                            spawned.transform.SetPositionAndRotation(house.Position(pendingIndex), house.PieceRotation(pendingIndex));
                            spawned.transform.localScale = Vector3.one * piece.Scale;
                        }, spawned =>
                        {
                            spawned.Prefab.SaveMode = SaveMode.Ignore;
                            spawned.transform.localScale = Vector3.one * piece.Scale;
                        });
                    if (!IsAlive(result) || !result.Prefab.IsSyncingPosition ||
                        (piece.CollisionLayer != null && !HasSolidCollider(result, piece.CollisionLayer, false)))
                        throw new InvalidOperationException($"Prefab {piece.PrefabHash} did not produce a solid synchronizable entity.");
                    house.Pieces[pendingIndex] = result;
                    result.DestroyedByScene += (destroyed, isUnload) => PieceDestroyed(house, pendingIndex, destroyed, isUnload);
                }
                catch (Exception exception)
                {
                    if (piece.Decoration) SkipDecoration(house, pendingIndex, exception.Message);
                    else Fail(house, exception.Message);
                }
            }
        }

        private static bool IsAlive(NetworkEntity entity) => entity != null && !entity.IsBeingDestroyed;

        private static void SkipDecoration(PlacedHouse house, int index, string message)
        {
            house.SkippedDecorations.Add(index);
            MelonLogger.Warning($"Building '{house.Name}': skipped decorative prefab {house.Design.Pieces[index].PrefabHash}: {message}");
            NetworkEntity entity = house.Pieces[index];
            if (IsAlive(entity))
            {
                try { entity.SceneDestroy(); }
                catch (Exception exception) { MelonLogger.Warning($"Could not clean up decoration: {exception.Message}"); }
            }
        }

        private static void PieceDestroyed(PlacedHouse house, int index, NetworkEntity destroyed, bool isUnload)
        {
            if (shuttingDown || house.Deleting || house.SkippedDecorations.Contains(index) ||
                !ReferenceEquals(scene, NetworkSceneManager.Current) ||
                !Houses.TryGetValue(house.Name, out PlacedHouse current) || !ReferenceEquals(house, current) ||
                !ReferenceEquals(house.Pieces[index], destroyed)) return;
            house.Pieces[index] = null;
            // Unloaded decor may return. Genuinely broken furniture retains its saved removal index.
            if (!isUnload && house.Design.Pieces[index].Decoration)
            {
                if (house.RemovedDecorations.Add(index)) TrySave(out _);
                return;
            }
            house.QueuePiece(index);
            house.ResetBlockedChecks();
            nextTick = 0f;
        }

        private static void Fail(PlacedHouse house, string message)
        {
            house.Failure = message;
            MelonLogger.Error($"House '{house.Name}' stopped: {message}. Delete it to remove any placed pieces.");
        }

        public static void Shutdown()
        {
            shuttingDown = true;
            if (IsRunningServer && ReferenceEquals(scene, NetworkSceneManager.Current) && ReferenceEquals(worldServer, ServerHandler.Current))
                foreach (var entity in Houses.Values.SelectMany(house => house.Pieces).Where(IsAlive))
                    entity.SceneDestroy();
            Houses.Clear();
            scene = null;
            worldServer = null;
            storagePath = null;
        }
    }
}
