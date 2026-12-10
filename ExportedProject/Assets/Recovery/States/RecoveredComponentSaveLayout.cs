using System;
using System.Collections.Generic;
using System.IO;
using Core.Actors;
using Core.Actors.Components;
using System.Linq;
using Core.Actors.Modules;
using Core.Serialization;

namespace GGT.Recovery.States
{
    // Some early recovered PC builds wrote only the actor key and presence byte
    // for component serializers which had no implementation at that time.
    internal sealed class RecoveredComponentSaveLayout
    {
        readonly BinaryReader reader;
        readonly Dictionary<int, Actor> actors;
        readonly long sectionEnd;
        bool? omitted;
        bool omittedEventBodies;
        bool omittedAnimationEvents;
        bool validActorKeys = true;
        internal bool ValidateRegistries => omittedOutputData || omittedIconRef || interactionFormat != InteractionFormat.Current || Historical || omittedEventBodies || omittedAnimationEvents;
        internal bool ReadHistoricalEvents(Type type) =>
            (omittedEventBodies && type == typeof(ActorEventModule.Component)) ||
            (omittedAnimationEvents && type == typeof(AnimationModule.Component));
        internal bool Historical => omitted == true;

        RecoveredComponentSaveLayout(BinaryReader input, Dictionary<int, Actor> actorMap, long end)
        {
            reader = input;
            actors = actorMap;
            sectionEnd = end;
        }

        internal static RecoveredComponentSaveLayout Open(Serializer serializer)
        {
            if (!serializer.IsReading || serializer.IsNetworking || serializer.Version != 103) return null;
            var manager = SerializationManager.Instance;
            if (manager == null || !ReferenceEquals(serializer, SerializationManager.__f_m_serializerRead(manager))) return null;
            var offsets = SerializationManager.__f_m_tocGuidToOffset(manager);
            if (offsets == null || offsets.Count == 0) return null;
            var input = serializer.BinaryReader;
            var stream = input.BaseStream;
            long start = stream.Position;
            long end;
            try
            {
                stream.Position = 0;
                end = input.ReadInt32(); // The native packet header points to the start of the TOC.
            }
            finally { stream.Position = start; }
            if (end < start || end > stream.Length) return null;
            foreach (int offset in offsets.Values)
                if (offset >= start && offset < end) end = offset;
            return new RecoveredComponentSaveLayout(input, ActorManager.Instance.m_actors, end);
        }

        byte Byte()
        {
            if (reader.BaseStream.Position >= sectionEnd) throw new InvalidDataException("Component section truncated");
            return reader.ReadByte();
        }
        bool Presence()
        {
            byte value = Byte();
            if (value > 1) throw new InvalidDataException("Invalid component presence byte");
            return value == 1;
        }
        int Number()
        {
            int value = Byte();
            if (value != 255) return value - 1;
            EnsureBytes(4);
            value = reader.ReadInt32();
            if (value >= -1 && value <= 253) throw new InvalidDataException("Noncanonical component count or identifier");
            return value;
        }
        void EnsureBytes(int bytes)
        {
            if (bytes > sectionEnd - reader.BaseStream.Position) throw new InvalidDataException("Component payload exceeds its section");
        }
        void Skip(int bytes)
        {
            EnsureBytes(bytes);
            reader.BaseStream.Position += bytes;
        }
        int Count()
        {
            int count = Number();
            if (count < -1 || count > sectionEnd - reader.BaseStream.Position) throw new InvalidDataException("Invalid component collection length");
            return count;
        }
        void MapInfo()
        {
            if (!Presence()) throw new InvalidDataException("Missing value-type action map information");
            Skip(16);
            Number();
        }
        void RichActionMap()
        {
            Skip(16);
            int assets = Count();
            for (int n = 0; n < assets; ++n) if (Presence()) Skip(16);
            Presence(); // Activated.
            MapInfo();
            int info = Count();
            for (int n = 0; n < info; ++n) if (Presence()) MapInfo();
        }
        void IntList()
        {
            int count = Count();
            for (int i = 0; i < count; i++) Number();
        }
        void PositionMap()
        {
            if (!Presence()) throw new InvalidDataException("Missing value-type action position map");
            int positions = Count();
            for (int i = 0; i < positions; i++)
            {
                Skip(16); // position UID key
                if (!Presence()) throw new InvalidDataException("Missing value-type active position");
                Number(); Number(); Skip(16);
                int potential = Count();
                for (int j = 0; j < potential; j++) { Number(); IntList(); }
            }
        }
        void Actions()
        {
            IntList(); // CurrentActiveActors
            PositionMap();
            int queues = Count();
            for (int i = 0; i < queues; i++)
            {
                Skip(16);
                if (!Presence()) throw new InvalidDataException("Missing value-type active queue");
                Skip(16);
                PositionMap();
            }
            Presence(); // Disabled
        }
        bool FollowingActionsTable()
        {
            int count = Count();
            if (count < 0 || count > actors.Count) return false;
            var ids = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                int id = Number();
                if (!actors.ContainsKey(id) || !ids.Add(id) || !Presence()) return false;
                Actions();
            }
            return true;
        }
        // Scans a complete candidate dictionary, then restores the original reader position.
        bool Fits(bool rich, bool includeFollowing, out int rows, out long end)
        {
            long start = reader.BaseStream.Position;
            rows = -1;
            end = -1;
            try
            {
                rows = Count();
                if (rows < 0 || rows > actors.Count) return false;
                var ids = new HashSet<int>();
                for (int n = 0; n < rows; ++n)
                {
                    int id = Number();
                    if (!actors.ContainsKey(id) || !ids.Add(id) || !Presence()) return false;
                    if (rich) RichActionMap();
                }
                end = reader.BaseStream.Position;
                return !includeFollowing || FollowingActionsTable();
            }
            catch (InvalidDataException) { return false; }
            catch (EndOfStreamException) { return false; }
            finally { reader.BaseStream.Position = start; }
        }

        enum InteractionFormat { Current, PresenceOnly, NoList }
        InteractionFormat interactionFormat = InteractionFormat.Current;

        void InteractionColumn(InteractionFormat format)
        {
            if (format == InteractionFormat.NoList) return;
            int rows = Count();
            for (int i = 0; i < rows; i++)
            {
                // List element then child instance; Info is a value type.
                if (!Presence() || !Presence()) throw new InvalidDataException("Missing interaction info instance");
                if (format == InteractionFormat.Current)
                {
                    Number(); Skip(16); // LogicId and LogicElement UID
                    Presence(); Presence(); Presence();
                }
            }
        }

        void GrowColumn()
        {
            // GrowModule.Component.SerializeChild, v103 on disk, with no game-state mutation.
            Skip(16); Number(); Number(); Number(); // GrowDef, charges, state, phase
            Skip(8); Number(); Number(); Number();  // two legacy floats and three counters
            int spawned = Count();
            var keys = new HashSet<int>();
            for (int i = 0; i < spawned; i++)
            {
                if (!keys.Add(Number())) throw new InvalidDataException("Duplicate grow spawn key");
                if (Presence()) { Number(); Skip(16); Number(); } // SpawnedItem
            }
            IntList(); Number(); Number(); // recent nodes and the two calendar times
        }

        void ScanComponentTable(Action payload)
        {
            int count = Count();
            if (count < 0 || count > actors.Count) throw new InvalidDataException("Invalid component table count");
            var ids = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                int id = Number();
                if (!actors.ContainsKey(id) || !ids.Add(id) || !Presence())
                    throw new InvalidDataException("Invalid component table actor or presence");
                payload();
            }
        }

        bool FitsInteraction(InteractionFormat format, out List<long> rowEnds)
        {
            long start = reader.BaseStream.Position;
            var boundaries = new List<long>();
            rowEnds = boundaries;
            try
            {
                ScanComponentTable(() => { InteractionColumn(format); boundaries.Add(reader.BaseStream.Position); });
                ScanComponentTable(GrowColumn); // type 74 follows InteractionComponent at 73
                // 75, GrowChildActorType.Component, has no serialized payload in the three builds.
                ScanComponentTable(() => { });
                // A zero Grow count inside an Info body can masquerade as two empty
                // tables. Check the following ImportExport registry header as well.
                int count = Count();
                if (count < 0 || count > actors.Count) return false;
                return count == 0 || (actors.ContainsKey(Number()) && Presence());
            }
            catch (InvalidDataException) { return false; }
            catch (EndOfStreamException) { return false; }
            finally { reader.BaseStream.Position = start; }
        }

        void ObserveInteraction()
        {
            long start = reader.BaseStream.Position;
            int count;
            try { count = Count(); }
            finally { reader.BaseStream.Position = start; }
            if (count == 0) return;
            bool current = FitsInteraction(InteractionFormat.Current, out var currentEnds);
            bool presence = FitsInteraction(InteractionFormat.PresenceOnly, out var presenceEnds);
            bool absent = FitsInteraction(InteractionFormat.NoList, out _);
            if (!current && !presence && !absent)
                throw new InvalidDataException("Unrecognized v103 Interaction/Grow registries");
            // Null or empty Info lists have identical bytes in the two list encodings.
            // Without a list column a nonempty table is never equivalent to either encoding.
            if ((absent && (presence || current)) || (presence && current && !currentEnds.SequenceEqual(presenceEnds)))
                throw new InvalidDataException("Ambiguous v103 Interaction/Grow registries");
            interactionFormat = current ? InteractionFormat.Current :
                presence ? InteractionFormat.PresenceOnly : InteractionFormat.NoList;
        }

        internal bool HasHistoricalInteraction(Type type) =>
            type == typeof(InteractionComponent) && interactionFormat != InteractionFormat.Current;

        internal void ReadHistoricalInteraction(ref IActorComponent item)
        {
            ReadOmittedComponent(); // required outer component instance
            if (interactionFormat == InteractionFormat.NoList) return;
            int count = Count();
            var component = (InteractionComponent)item;
            var list = count < 0 ? null : new List<InteractionComponent.Info>(count);
            for (int i = 0; i < count; i++)
            {
                if (!Presence() || !Presence()) throw new InvalidDataException("Missing historical interaction info");
                list.Add(default); // The older writer never wrote the five item fields.
            }
            InteractionComponent.__f_m_infoList(ref component) = list;
            item = component;
        }

        bool omittedOutputData;
        bool omittedIconRef;
        long expectedIconRegistry = -1;

        void FlagRef()
        {
            if (!Presence()) throw new InvalidDataException("Missing value-type data source reference");
            Skip(32); // CollectionId and ItemId, both UIDs
        }

        void ZoneBlockerColumn()
        {
            Skip(16); Number(); IntList(); Number(); FlagRef();
        }

        void DynamicSpawnColumn()
        {
            if (Historical) return; // The oldest component layout omitted the complete type-104 body.
            int count = Count();
            for (int i = 0; i < count; i++)
            {
                Skip(16); Number(); // NextSpawnMinute key (UID) and value
            }
        }

        sealed class OutputIconShape
        {
            internal readonly List<long> OutputRows = new List<long>();
            internal readonly List<long> IconRows = new List<long>();
            internal long IconStart;
            internal bool Equivalent(OutputIconShape other) => IconStart == other.IconStart &&
                OutputRows.SequenceEqual(other.OutputRows) && IconRows.SequenceEqual(other.IconRows);
        }

        OutputIconShape ProbeOutputAndIcons(bool outputFields, bool iconFields)
        {
            long start = reader.BaseStream.Position;
            try
            {
                var shape = new OutputIconShape();
                ScanComponentTable(() => { // 100 ManagedOutputModule.Component
                    if (!Presence()) throw new InvalidDataException("Missing value-type output data");
                    if (outputFields) { Skip(4); Presence(); } // Value and HasValue
                    shape.OutputRows.Add(reader.BaseStream.Position);
                });
                ScanComponentTable(() => { Number(); Presence(); }); // 101 MiniExport, v103
                shape.IconStart = reader.BaseStream.Position;
                ScanComponentTable(() => { // 102 UserIconModule.Component
                    if (iconFields) FlagRef();
                    shape.IconRows.Add(reader.BaseStream.Position);
                });
                ScanComponentTable(ZoneBlockerColumn); // 103
                ScanComponentTable(DynamicSpawnColumn); // 104
                int vehicles = Count(); // 105 VehicleDock, verify the next header
                if (vehicles < 0 || vehicles > actors.Count ||
                    (vehicles > 0 && (!actors.ContainsKey(Number()) || !Presence()))) return null;
                return shape;
            }
            catch (InvalidDataException) { return null; }
            catch (EndOfStreamException) { return null; }
            finally { reader.BaseStream.Position = start; }
        }

        void ObserveOutputAndIcons()
        {
            OutputIconShape selected = null;
            // Prefer the ordinary reader for empty tables where the encodings coincide.
            for (int mask = 3; mask >= 0; mask--)
            {
                bool outputFields = (mask & 2) != 0;
                bool iconFields = (mask & 1) != 0;
                var candidate = ProbeOutputAndIcons(outputFields, iconFields);
                if (candidate == null) continue;
                if (selected != null)
                {
                    if (!selected.Equivalent(candidate))
                        throw new InvalidDataException("Ambiguous v103 output and icon registries");
                    continue;
                }
                selected = candidate;
                omittedOutputData = !outputFields;
                omittedIconRef = !iconFields;
                expectedIconRegistry = candidate.IconStart;
            }
            if (selected == null) throw new InvalidDataException("Unrecognized v103 output and icon registries");
        }

        internal bool HasHistoricalOutputOrIcon(Type type) =>
            (omittedOutputData && type == typeof(Core.Actors.Managed.ManagedOutputModule.Component)) ||
            (omittedIconRef && type == typeof(Core.UserIcons.UserIconModule.Component));

        internal void ReadHistoricalOutputOrIcon(Type type)
        {
            ReadOmittedComponent(); // Outer value-type presence
            if (type == typeof(Core.Actors.Managed.ManagedOutputModule.Component) && !Presence())
                throw new InvalidDataException("Missing historical output data");
            // The old code wrote no other data. Preserve the component and its authored defaults.
        }

        void EventList(bool rich, ref int instances)
        {
            int count = Count();
            for (int i = 0; i < count; i++)
            {
                if (!Presence()) continue;
                if (!Presence()) throw new InvalidDataException("Missing nested event instance");
                instances++;
                if (rich) RichEvent();
            }
        }
        void RichEvent()
        {
            Skip(16); // event asset UID
            if (Presence()) { Skip(4); Presence(); Presence(); } // Time, IsComplete, FadeOnComplete
        }
        bool FitsEventTable(bool animation, bool rich, out int instances)
        {
            long start = reader.BaseStream.Position;
            instances = 0;
            try
            {
                int rows = Count();
                if (rows < 0 || rows > actors.Count) return false;
                var ids = new HashSet<int>();
                for (int i = 0; i < rows; i++)
                {
                    int id = Number();
                    if (!actors.ContainsKey(id) || !ids.Add(id) || !Presence()) return false;
                    EventList(rich, ref instances);
                    if (!animation) EventList(rich, ref instances);
                    else if (Presence())
                    {
                        instances++;
                        if (rich) RichEvent();
                    }
                }

                // ActorState (13) follows ActorEvent (12). Colour (15) follows Animation (14).
                // Colour serializes no data in either layout.
                int states = Count();
                if (states < 0 || states > actors.Count) return false;
                ids.Clear();
                for (int i = 0; i < states; i++)
                {
                    int id = Number();
                    if (!actors.ContainsKey(id) || !ids.Add(id) || !Presence()) return false;
                    if (animation || Historical) continue;
                    int count = Count();
                    for (int j = 0; j < count; j++)
                    {
                        if (!Presence()) throw new InvalidDataException("Missing actor state enum");
                        Number();
                    }
                }
                return true;
            }
            catch (InvalidDataException) { return false; }
            catch (EndOfStreamException) { return false; }
            finally { reader.BaseStream.Position = start; }
        }

        List<ActorEventSO.Instance> ReadOmittedEventList()
        {
            int count = Count();
            if (count < 0) return null;
            var events = new List<ActorEventSO.Instance>();
            for (int i = 0; i < count; i++)
            {
                if (!Presence()) { events.Add(null); continue; }
                if (!Presence()) throw new InvalidDataException("Missing nested event instance");
                // The old writer stored the two presence bytes and no event identity or state.
            }
            return events;
        }
        internal void ReadOmittedEvents(ref IActorComponent item)
        {
            ReadOmittedComponent();
            if (item is AnimationModule.Component animation)
            {
                animation.animEvents = ReadOmittedEventList();
                Presence(); // The held event has only the one presence flag at this site.
                animation.heldEvent = null;
                item = animation;
                return;
            }
            var component = (ActorEventModule.Component)item;
            component.Events = ReadOmittedEventList();
            component.QueuedEvents = ReadOmittedEventList();
            item = component;
        }

        internal void Observe(Type type)
        {
            if (type == typeof(InteractionComponent)) { ObserveInteraction(); return; }
            if (type == typeof(Core.Actors.Managed.ManagedOutputModule.Component)) { ObserveOutputAndIcons(); return; }
            if (type == typeof(Core.UserIcons.UserIconModule.Component) && expectedIconRegistry >= 0 &&
                reader.BaseStream.Position != expectedIconRegistry)
                throw new InvalidDataException("Unexpected user icon registry boundary");
            if (type == typeof(BlackboardComponent))
            {
                // The first nonempty native BlackboardComponent has another 0/1 child
                // presence after its row header. A verified empty-body table with a
                // non-boolean there excludes the native encoding before ActionMap.
                if (!Fits(false, false, out int count, out _) || count == 0) return;
                long start = reader.BaseStream.Position;
                try
                {
                    Count(); Number(); Presence();
                    if (Byte() > 1) omitted = true;
                }
                finally { reader.BaseStream.Position = start; }
            }
            bool animation = type == typeof(AnimationModule.Component);
            if (omitted.HasValue && (type == typeof(ActorEventModule.Component) || (animation && !Historical)))
            {
                if (!FitsEventTable(animation, false, out int missing) || missing == 0) return;
                if (FitsEventTable(animation, true, out _))
                    throw new InvalidDataException("Ambiguous saved actor event instance layouts");
                if (animation) omittedAnimationEvents = true;
                else omittedEventBodies = true;
                return;
            }
            if (type != typeof(ActionMapModule.Component)) return;
            bool empty = Fits(false, true, out _, out long oldEnd);
            bool rich = Fits(true, true, out _, out long nativeEnd);
            if (!empty && !rich)
            {
                if (Historical) throw new InvalidDataException("Unrecognized ActionMap layout in a historical component section");
                return; // The native reader owns layouts beyond the two recognized here.
            }
            if (empty && rich)
            {
                if (oldEnd != nativeEnd) throw new InvalidDataException("Ambiguous saved ActionMap component layouts");
                return; // Empty or byte-identical layouts require no adaptation.
            }
            if (omitted.HasValue && omitted.Value != empty)
                throw new InvalidDataException("Inconsistent saved component layouts");
            omitted = empty;
        }

        internal void TrackActor(int id, HashSet<int> seen)
        {
            if (!actors.ContainsKey(id) || !seen.Add(id)) validActorKeys = false;
            if (ValidateRegistries && !validActorKeys) throw new InvalidDataException("Invalid or duplicate actor key in recovered component registry");
        }
        internal void ReadOmittedComponent()
        {
            if (!Presence()) throw new InvalidDataException("Missing saved component instance");
        }
        internal void VerifyActorTail()
        {
            if (!ValidateRegistries) return;
            if (!validActorKeys) throw new InvalidDataException("Invalid actor key in recovered component section");
            long start = reader.BaseStream.Position;
            try
            {
                int reserved = Count();
                var keys = new HashSet<(long, long)>();
                for (int i = 0; i < reserved; ++i)
                {
                    EnsureBytes(16);
                    if (!keys.Add((reader.ReadInt64(), reader.ReadInt64()))) throw new InvalidDataException("Duplicate reserved actor UID");
                    Number();
                }
                int touched = Count();
                for (int i = 0; i < touched; ++i)
                {
                    if (!Presence()) throw new InvalidDataException("Missing touched actor UID");
                    Skip(16);
                }
                if (reader.BaseStream.Position != sectionEnd)
                    throw new InvalidDataException("Legacy actor registries did not end at the next packet section");
            }
            finally { reader.BaseStream.Position = start; }
        }
    }
}
