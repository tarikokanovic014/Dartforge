using System;
using UnityEngine;

namespace DartGame
{
    public enum LandingKind
    {
        /// <summary>Stuck in the scoring area of the board (or the black number ring).</summary>
        Board,
        /// <summary>Hit a wire (or a glancing angle) and fell out - scores nothing.</summary>
        BounceOut,
        /// <summary>Stuck in the catch ring / cabinet.</summary>
        Surround,
        /// <summary>Hit the wall and dropped.</summary>
        Wall,
        /// <summary>Landed on the floor.</summary>
        Floor,
        /// <summary>Stuck in the back of another dart.</summary>
        RobinHood
    }

    public struct LandingInfo
    {
        public LandingKind Kind;
        public HitResult Hit;
        public Vector2 BoardPoint;
        public string Note;
    }

    /// <summary>
    /// A thrown dart: integrates the flight model, resolves impacts (board, spider wires, other darts, surround,
    /// wall, floor), then either sticks with a short vibration or turns into a tumbling rigid body.
    /// </summary>
    [RequireComponent(typeof(DartVisual))]
    public class DartProjectile : MonoBehaviour
    {
        enum State { Idle, Flying, Stuck, Falling, Resting }

        public static readonly Vector3 RoomMin = new Vector3(-2.45f, 0f, -5.45f);
        public static readonly Vector3 RoomMax = new Vector3(2.45f, 2.78f, 0.25f);
        public const float MatTop = 0.008f;

        public DartVisual Visual { get; private set; }
        public DartFlightSimulator Sim { get; private set; }
        public bool HasLanded { get; private set; }
        public LandingInfo Landing { get; private set; }
        public bool IsStuckInBoard => m_State == State.Stuck && Landing.Kind == LandingKind.Board;
        public bool IsAtRest => m_State == State.Stuck || m_State == State.Resting;

        public event Action<DartProjectile> Landed;

        Dartboard m_Board;
        State m_State = State.Idle;
        float m_Accumulator;
        Rng m_Rng;
        DartProjectile m_IgnoreDart;
        float m_IgnoreUntil;
        Vector2 m_BoardPoint;

        // Stuck vibration.
        Vector3 m_StuckTip;
        Quaternion m_StuckRotation;
        Vector3 m_WobbleAxis;
        float m_WobbleAmplitude;
        float m_StuckTime;

        Rigidbody m_Body;
        float m_FallTime;
        float m_LastClatter;

        void Awake()
        {
            Visual = GetComponent<DartVisual>();
        }

        public void Launch(Dartboard board, Vector3 comPosition, Vector3 velocity, Quaternion rotation, Vector3 angularVelocity, int seed)
        {
            m_Board = board;
            m_Rng = new Rng(seed);
            Sim = new DartFlightSimulator(Visual.Model);
            Sim.Reset(comPosition, velocity, rotation, angularVelocity);
            m_State = State.Flying;
            m_Accumulator = 0f;
            ApplySimTransform();
            AudioManager.Play(Sfx.Whoosh, comPosition, 0.25f);
        }

        void ApplySimTransform()
        {
            transform.SetPositionAndRotation(Sim.State.Position, Sim.State.Rotation);
        }

        void Update()
        {
            switch (m_State)
            {
                case State.Flying:
                    UpdateFlight(Mathf.Min(Time.deltaTime, 0.05f));
                    break;
                case State.Stuck:
                    UpdateStuck();
                    break;
                case State.Falling:
                    UpdateFalling();
                    break;
            }
        }

        void UpdateFlight(float dt)
        {
            m_Accumulator += dt;
            while (m_Accumulator >= DartFlightSimulator.FixedStep && m_State == State.Flying)
            {
                m_Accumulator -= DartFlightSimulator.FixedStep;
                Vector3 prevTip = Sim.TipPosition;
                Sim.Step();
                Vector3 tip = Sim.TipPosition;
                if (ResolveCollisions(prevTip, tip)) break;
                if (Sim.State.Time > 4f)
                {
                    StartFalling(Sim.State.Velocity * 0.3f, LandingKind.Floor, "Daneben");
                    break;
                }
            }
            if (m_State == State.Flying) ApplySimTransform();
        }

        // ----- Collision resolution -----------------------------------------------------------------------------

        bool ResolveCollisions(Vector3 prevTip, Vector3 tip)
        {
            if (CheckStuckDarts(prevTip, tip)) return m_State != State.Flying;

            float face = m_Board.FaceZ;
            if (prevTip.z < face && tip.z >= face)
            {
                Vector3 hit = Intersect(prevTip, tip, face);
                Vector2 p = m_Board.ToBoard(hit);
                if (p.magnitude <= BoardGeometry.BoardRadius)
                {
                    BoardImpact(hit, p);
                    return true;
                }
            }

            float surroundZ = face + DartboardMeshes.SurroundFrontZ;
            if (prevTip.z < surroundZ && tip.z >= surroundZ)
            {
                Vector3 hit = Intersect(prevTip, tip, surroundZ);
                Vector2 p = m_Board.ToBoard(hit);
                float r = p.magnitude;
                if (r > BoardGeometry.BoardRadius && r <= DartboardMeshes.SurroundOuterRadius)
                {
                    StickInSoftMaterial(hit, p, LandingKind.Surround, "Catchring");
                    return true;
                }
            }

            float wallZ = face + RoomBuilder.CabinetBackZ;
            if (prevTip.z < wallZ && tip.z >= wallZ)
            {
                Vector3 hit = Intersect(prevTip, tip, wallZ);
                Vector2 p = m_Board.ToBoard(hit);
                if (RoomBuilder.IsCabinetArea(p))
                {
                    // Soft wood / cork backboard of the cabinet: the dart sticks.
                    StickInSoftMaterial(hit, p, LandingKind.Surround, "Schrank");
                }
                else
                {
                    AudioManager.Play(Sfx.Clack, hit, 0.6f, 0.7f);
                    Vector3 v = Sim.State.Velocity;
                    v.z = -Mathf.Abs(v.z) * 0.2f;
                    StartFalling(v * 0.5f, LandingKind.Wall, "Wand");
                }
                return true;
            }

            if (tip.y <= MatTop)
            {
                FloorImpact(tip);
                return true;
            }

            if (tip.x < RoomMin.x || tip.x > RoomMax.x || tip.y > RoomMax.y || tip.z < RoomMin.z)
            {
                Vector3 v = Sim.State.Velocity * -0.2f;
                StartFalling(v, LandingKind.Wall, "Wand");
                return true;
            }
            return false;
        }

        static Vector3 Intersect(Vector3 a, Vector3 b, float z)
        {
            float t = Mathf.Clamp01((z - a.z) / Mathf.Max(1e-7f, b.z - a.z));
            return Vector3.Lerp(a, b, t);
        }

        float KineticEnergy => 0.5f * Visual.Model.Mass * Sim.State.Velocity.sqrMagnitude;

        void BoardImpact(Vector3 hitWorld, Vector2 p)
        {
            float angle = Vector3.Angle(Sim.Axis, Vector3.forward); // 0 = perpendicular to the board
            float energy = KineticEnergy;
            var decision = ImpactResolver.Resolve(p, angle, energy, m_Rng);
            if (decision.BounceOut)
            {
                BounceOut(hitWorld, decision.Note);
                return;
            }

            Quaternion rotation = Sim.State.Rotation;
            if (decision.TiltDegrees > 0f)
            {
                Vector3 axis = Vector3.Cross(Vector3.forward, new Vector3(decision.TiltDirection.x, decision.TiltDirection.y, 0f));
                if (axis.sqrMagnitude > 1e-8f) rotation = Quaternion.AngleAxis(decision.TiltDegrees, axis.normalized) * rotation;
            }
            StickInBoard(decision.Point, rotation, energy, decision.Note);
        }

        void StickInBoard(Vector2 p, Quaternion rotation, float energy, string note)
        {
            // Sisal is soft: depth depends on the kinetic energy (~0.3-0.5 J for a normal throw).
            float depth = Mathf.Clamp(0.0045f + energy * 0.016f, 0.004f, 0.014f);
            rotation = Droop(rotation);
            rotation = AvoidFlightOverlap(p, rotation);

            Vector3 axis = rotation * Vector3.forward;
            Vector3 entry = m_Board.ToWorld(p);
            Vector3 tip = entry + axis * (depth / Mathf.Max(0.3f, axis.z));
            Stick(tip, rotation, Mathf.Clamp(Sim.State.Velocity.magnitude * 0.35f, 0.6f, 2.8f));

            m_BoardPoint = p;
            m_Board.RegisterStuck(this);
            AudioManager.Play(Sfx.Thud, entry, 0.9f, Mathf.Lerp(1.08f, 0.92f, Mathf.InverseLerp(0.015f, 0.03f, Visual.Model.Mass)));
            Finish(new LandingInfo { Kind = LandingKind.Board, Hit = m_Board.Score(p), BoardPoint = p, Note = note });
        }

        void StickInSoftMaterial(Vector3 hit, Vector2 p, LandingKind kind, string note)
        {
            Quaternion rotation = Droop(Sim.State.Rotation);
            Vector3 axis = rotation * Vector3.forward;
            Stick(hit + axis * 0.006f, rotation, 1f);
            m_BoardPoint = p;
            AudioManager.Play(Sfx.Thud, hit, 0.5f, 0.75f);
            Finish(new LandingInfo { Kind = kind, Hit = HitResult.Miss, BoardPoint = p, Note = note });
        }

        /// <summary>Gravity lets the tail sag a little once the dart hangs in the board.</summary>
        Quaternion Droop(Quaternion rotation)
        {
            Vector3 axis = rotation * Vector3.forward;
            Vector3 side = Vector3.Cross(axis, Vector3.up);
            if (side.sqrMagnitude < 1e-6f) return rotation;
            float lever = (Visual.Model.Length - Visual.Model.CenterOfMass) / Visual.Model.Length;
            float droop = m_Rng.Range(0.6f, 1.6f) * lever * 3f;
            // Positive rotation about 'side' lifts the tip / lowers the tail.
            return Quaternion.AngleAxis(droop, side.normalized) * rotation;
        }

        /// <summary>Rolls (and slightly tilts) the dart so its flights do not intersect neighbouring flights.</summary>
        Quaternion AvoidFlightOverlap(Vector2 p, Quaternion rotation)
        {
            float span = Visual.Model.FlightSemiSpan;
            DartProjectile nearest = null;
            float nearestDist = float.MaxValue;
            foreach (var other in m_Board.StuckDarts)
            {
                if (other == this || other == null) continue;
                float dist = (other.m_BoardPoint - p).magnitude;
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = other;
                }
            }
            if (nearest == null || nearestDist > span * 2.6f) return rotation;

            Vector3 axis = rotation * Vector3.forward;
            Vector3 flightCentre = m_Board.ToWorld(p) - axis * (Visual.Model.FlightCentroid);
            Quaternion best = rotation;
            float bestScore = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Quaternion candidate = Quaternion.AngleAxis(i * 11.25f, axis) * rotation;
                float score = MinWingDistance(candidate, flightCentre, nearest);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            // Flights push each other apart: tilt away from the neighbour.
            Vector2 awayDir = (p - nearest.m_BoardPoint);
            if (awayDir.sqrMagnitude > 1e-8f)
            {
                awayDir.Normalize();
                float push = Mathf.Clamp01(1f - nearestDist / (span * 2.6f)) * 4f;
                Vector3 tiltAxis = Vector3.Cross(new Vector3(awayDir.x, awayDir.y, 0f), Vector3.forward);
                // Tail moves away from the neighbour.
                best = Quaternion.AngleAxis(push, tiltAxis) * best;
            }
            return best;
        }

        float MinWingDistance(Quaternion rotation, Vector3 flightCentre, DartProjectile other)
        {
            float span = Visual.Model.FlightSemiSpan * 0.8f;
            float min = float.MaxValue;
            Vector3 otherCentre = other.transform.position - other.transform.forward * (other.Visual.Model.FlightCentroid - other.Visual.Model.CenterOfMass);
            for (int a = 0; a < 4; a++)
            {
                Vector3 wa = flightCentre + rotation * Quaternion.AngleAxis(45f + a * 90f, Vector3.forward) * Vector3.right * span;
                for (int b = 0; b < 4; b++)
                {
                    Vector3 wb = otherCentre + other.transform.rotation * Quaternion.AngleAxis(45f + b * 90f, Vector3.forward) * Vector3.right * span;
                    min = Mathf.Min(min, (wa - wb).sqrMagnitude);
                }
            }
            return min;
        }

        void Stick(Vector3 tip, Quaternion rotation, float wobbleDegrees)
        {
            m_StuckTip = tip;
            m_StuckRotation = rotation;
            Vector3 axis = rotation * Vector3.forward;
            Vector3 random = new Vector3(m_Rng.Range(-1f, 1f), m_Rng.Range(-1f, 1f), m_Rng.Range(-1f, 1f));
            m_WobbleAxis = Vector3.Cross(axis, random).normalized;
            if (m_WobbleAxis.sqrMagnitude < 0.5f) m_WobbleAxis = Vector3.Cross(axis, Vector3.up).normalized;
            m_WobbleAmplitude = wobbleDegrees;
            m_StuckTime = 0f;
            m_State = State.Stuck;
            PlaceByTip(m_StuckTip, m_StuckRotation);
        }

        void PlaceByTip(Vector3 tip, Quaternion rotation)
        {
            Vector3 axis = rotation * Vector3.forward;
            transform.SetPositionAndRotation(tip - axis * Visual.Model.CenterOfMass, rotation);
        }

        void UpdateStuck()
        {
            if (m_WobbleAmplitude <= 0f) return;
            m_StuckTime += Time.deltaTime;
            float decay = Mathf.Exp(-m_StuckTime / 0.09f);
            float angle = m_WobbleAmplitude * decay * Mathf.Sin(m_StuckTime * 2f * Mathf.PI * 19f);
            PlaceByTip(m_StuckTip, Quaternion.AngleAxis(angle, m_WobbleAxis) * m_StuckRotation);
            if (decay < 0.01f)
            {
                m_WobbleAmplitude = 0f;
                PlaceByTip(m_StuckTip, m_StuckRotation);
            }
        }

        // ----- Other darts --------------------------------------------------------------------------------------

        bool CheckStuckDarts(Vector3 prevTip, Vector3 tip)
        {
            foreach (var other in m_Board.StuckDarts)
            {
                if (other == null || other == this) continue;
                if (other == m_IgnoreDart && Sim.State.Time < m_IgnoreUntil) continue;

                var m = other.Visual.Model;
                Vector3 axis = other.transform.forward;
                Vector3 otherTip = other.transform.position + axis * m.CenterOfMass;
                Vector3 barrelStart = otherTip - axis * m.TipEnd;
                Vector3 barrelEnd = otherTip - axis * m.BarrelEnd;
                Vector3 shaftEnd = otherTip - axis * m.ShaftEnd;
                Vector3 tail = otherTip - axis * m.Length;

                // Robin Hood: straight into the back of the other dart's shaft.
                float dTail = DartMath.SegmentSegmentDistance(prevTip, tip, shaftEnd - axis * 0.001f, shaftEnd + axis * 0.004f, out _, out _);
                if (dTail < 0.0022f && Vector3.Angle(Sim.Axis, axis) < 14f)
                {
                    RobinHood(other, shaftEnd);
                    return true;
                }

                // Metal on metal: barrel or shaft.
                float dBarrel = DartMath.SegmentSegmentDistance(prevTip, tip, barrelStart, barrelEnd, out float s1, out float t1);
                float dShaft = DartMath.SegmentSegmentDistance(prevTip, tip, barrelEnd, shaftEnd, out float s2, out float t2);
                if (dBarrel < m.MaxRadius + 0.0004f || dShaft < 0.0027f)
                {
                    bool barrel = dBarrel < m.MaxRadius + 0.0004f;
                    Vector3 onAxis = barrel ? Vector3.Lerp(barrelStart, barrelEnd, t1) : Vector3.Lerp(barrelEnd, shaftEnd, t2);
                    Vector3 contact = Vector3.Lerp(prevTip, tip, barrel ? s1 : s2);
                    DeflectOffDart(other, contact, onAxis, barrel);
                    return true;
                }

                // Flights: thin film, the point punches through or pushes it aside.
                if (HitsFlight(prevTip, tip, other, axis, otherTip))
                {
                    AudioManager.Play(Sfx.FlightHit, tip, 0.5f, 1.3f);
                    var st = Sim.State;
                    st.Velocity *= m_Rng.Range(0.94f, 0.98f);
                    Vector3 kick = new Vector3(m_Rng.Range(-1f, 1f), m_Rng.Range(-1f, 1f), 0f);
                    st.Velocity = Quaternion.AngleAxis(m_Rng.Range(0.8f, 2.5f), kick) * st.Velocity;
                    Sim.State = st;
                    other.PushFlight(m_Rng);
                    m_IgnoreDart = other;
                    m_IgnoreUntil = Sim.State.Time + 0.03f;
                    return true;
                }
            }
            return false;
        }

        bool HitsFlight(Vector3 prevTip, Vector3 tip, DartProjectile other, Vector3 axis, Vector3 otherTip)
        {
            var m = other.Visual.Model;
            var outline = DartProfiles.FlightOutline(other.Visual.Design.flightShape);
            float len = DartProfiles.FlightLength(other.Visual.Design.flightShape) / 1000f;
            Vector3 flightFront = otherTip - axis * m.FlightStart;
            for (int k = 0; k < 4; k++)
            {
                Vector3 radial = other.transform.rotation * Quaternion.AngleAxis(45f + k * 90f, Vector3.forward) * Vector3.right;
                Vector3 normal = Vector3.Cross(axis, radial);
                float d0 = Vector3.Dot(prevTip - flightFront, normal);
                float d1 = Vector3.Dot(tip - flightFront, normal);
                const float tol = 0.0006f;
                if (Mathf.Sign(d0) == Mathf.Sign(d1) && Mathf.Min(Mathf.Abs(d0), Mathf.Abs(d1)) > tol) continue;
                float t = Mathf.Abs(d0 - d1) > 1e-9f ? Mathf.Clamp01(d0 / (d0 - d1)) : 0f;
                Vector3 q = Vector3.Lerp(prevTip, tip, t) - flightFront;
                float u = -Vector3.Dot(q, axis) * 1000f;   // mm behind the flight front
                float v = Vector3.Dot(q, radial) * 1000f;  // mm out along this wing
                if (u < 0f || u > len * 1000f || v < 1.5f) continue;
                if (v < SpanAt(outline, u)) return true;
            }
            return false;
        }

        static float SpanAt(System.Collections.Generic.List<Vector2> outline, float u)
        {
            for (int i = 0; i + 1 < outline.Count; i++)
            {
                if (u >= outline[i].x && u <= outline[i + 1].x)
                {
                    float t = (u - outline[i].x) / Mathf.Max(1e-5f, outline[i + 1].x - outline[i].x);
                    return Mathf.Lerp(outline[i].y, outline[i + 1].y, t);
                }
            }
            return 0f;
        }

        /// <summary>Another dart hit this dart's flight: it gets pushed around a little.</summary>
        void PushFlight(Rng rng)
        {
            if (m_State != State.Stuck) return;
            Vector3 axis = m_StuckRotation * Vector3.forward;
            m_StuckRotation = Quaternion.AngleAxis(rng.Range(-30f, 30f), axis) * m_StuckRotation;
            Vector3 side = Vector3.Cross(axis, new Vector3(rng.Range(-1f, 1f), rng.Range(-1f, 1f), 0f)).normalized;
            if (side.sqrMagnitude > 0.5f) m_StuckRotation = Quaternion.AngleAxis(rng.Range(1f, 3.5f), side) * m_StuckRotation;
            m_WobbleAmplitude = 2.5f;
            m_StuckTime = 0f;
        }

        void DeflectOffDart(DartProjectile other, Vector3 contact, Vector3 onAxis, bool barrel)
        {
            AudioManager.Play(Sfx.Clack, contact, 0.8f);
            Vector3 n = contact - onAxis;
            if (n.sqrMagnitude < 1e-10f) n = new Vector3(m_Rng.Range(-1f, 1f), m_Rng.Range(-1f, 1f), 0f);
            n.Normalize();

            var st = Sim.State;
            Vector3 v = st.Velocity;
            float vn = Vector3.Dot(v, n);
            if (vn < 0f) v -= (1f + 0.35f) * vn * n;
            v *= barrel ? 0.72f : 0.85f;
            st.Velocity = v;
            // The collision spins the dart.
            Vector3 spinAxis = Vector3.Cross(Sim.Axis, n).normalized;
            st.AngularMomentum += spinAxis * (m_Rng.Range(8f, 25f) * Visual.Model.InertiaTransverse);
            Sim.State = st;

            m_IgnoreDart = other;
            m_IgnoreUntil = Sim.State.Time + 0.03f;
            other.PushFlight(m_Rng);
        }

        void RobinHood(DartProjectile other, Vector3 shaftEnd)
        {
            AudioManager.Play(Sfx.Clack, shaftEnd, 0.9f, 1.2f);
            Quaternion rotation = other.transform.rotation;
            Vector3 axis = rotation * Vector3.forward;
            Stick(shaftEnd + axis * 0.012f, rotation, 1.2f);
            transform.SetParent(other.transform, true);
            Finish(new LandingInfo { Kind = LandingKind.RobinHood, Hit = HitResult.Miss, BoardPoint = other.m_BoardPoint, Note = "Robin Hood!" });
        }

        // ----- Falling ------------------------------------------------------------------------------------------

        void BounceOut(Vector3 at, string note)
        {
            AudioManager.Play(Sfx.Clink, at, 1f);
            Vector3 v = Sim.State.Velocity;
            v.z = -Mathf.Abs(v.z) * m_Rng.Range(0.12f, 0.25f);
            v.x *= 0.3f;
            v.y = v.y * 0.3f + m_Rng.Range(-0.2f, 0.4f);
            v += new Vector3(m_Rng.Range(-0.3f, 0.3f), 0f, 0f);
            StartFalling(v, LandingKind.BounceOut, note);
        }

        void FloorImpact(Vector3 tip)
        {
            Vector3 v = Sim.State.Velocity;
            float steep = Vector3.Angle(Sim.Axis, Vector3.down);
            if (steep < 55f && v.magnitude > 2.5f)
            {
                // The point digs into the rubber mat / wooden floor.
                Quaternion rot = Sim.State.Rotation;
                Vector3 axis = rot * Vector3.forward;
                Stick(new Vector3(tip.x, MatTop, tip.z) + axis * 0.004f, rot, 1.5f);
                AudioManager.Play(Sfx.Thud, tip, 0.5f, 0.6f);
                Finish(new LandingInfo { Kind = LandingKind.Floor, Hit = HitResult.Miss, Note = "Boden" });
                return;
            }
            StartFalling(new Vector3(v.x * 0.3f, Mathf.Abs(v.y) * 0.2f, v.z * 0.3f), LandingKind.Floor, "Boden");
        }

        void StartFalling(Vector3 velocity, LandingKind kind, string note)
        {
            m_State = State.Falling;
            ApplySimTransform();
            var model = Visual.Model;

            var col = gameObject.AddComponent<CapsuleCollider>();
            col.direction = 2;
            col.radius = Mathf.Max(0.0035f, model.MaxRadius);
            col.height = model.Length;
            col.center = new Vector3(0f, 0f, model.CenterOfMass - model.Length * 0.5f);
            col.sharedMaterial = SharedPhysicsMaterial;

            m_Body = gameObject.AddComponent<Rigidbody>();
            m_Body.mass = model.Mass;
            m_Body.centerOfMass = Vector3.zero;
            m_Body.inertiaTensor = new Vector3(model.InertiaTransverse, model.InertiaTransverse, Mathf.Max(model.InertiaAxial, 1e-7f));
            m_Body.inertiaTensorRotation = Quaternion.identity;
            m_Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            m_Body.interpolation = RigidbodyInterpolation.Interpolate;
            m_Body.maxAngularVelocity = 60f;
            m_Body.linearDamping = 0.05f;
            m_Body.angularDamping = 0.2f;
            m_Body.linearVelocity = velocity;
            m_Body.angularVelocity = new Vector3(m_Rng.Range(-18f, 18f), m_Rng.Range(-18f, 18f), m_Rng.Range(-8f, 8f));
            m_FallTime = 0f;

            Finish(new LandingInfo { Kind = kind, Hit = HitResult.Miss, Note = note });
        }

        static PhysicsMaterial s_Material;

        static PhysicsMaterial SharedPhysicsMaterial
        {
            get
            {
                if (s_Material == null)
                {
                    s_Material = new PhysicsMaterial("Dart")
                    {
                        bounciness = 0.3f,
                        dynamicFriction = 0.35f,
                        staticFriction = 0.5f,
                        bounceCombine = PhysicsMaterialCombine.Average,
                        frictionCombine = PhysicsMaterialCombine.Average
                    };
                }
                return s_Material;
            }
        }

        void UpdateFalling()
        {
            m_FallTime += Time.deltaTime;
            if (m_Body == null) return;
            if (m_FallTime > 6f || (m_FallTime > 0.5f && m_Body.IsSleeping()))
            {
                m_State = State.Resting;
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < 0.4f || Time.time - m_LastClatter < 0.08f) return;
            m_LastClatter = Time.time;
            AudioManager.Play(Sfx.Clatter, transform.position, Mathf.Clamp01(speed / 3f), 1f);
        }

        // ----- Completion / removal -------------------------------------------------------------------------------

        void Finish(LandingInfo info)
        {
            if (HasLanded) return;
            HasLanded = true;
            Landing = info;
            Landed?.Invoke(this);
        }

        /// <summary>Pulls the dart out of the board (animated) and destroys it.</summary>
        public void Collect(float delay)
        {
            StartCoroutine(CollectRoutine(delay));
        }

        System.Collections.IEnumerator CollectRoutine(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (m_State == State.Stuck && Landing.Kind == LandingKind.Board)
            {
                m_Board.AddHole(m_BoardPoint);
                AudioManager.Play(Sfx.Pull, transform.position, 0.6f);
            }
            m_Board?.Unregister(this);

            if (m_Body != null)
            {
                Destroy(gameObject);
                yield break;
            }

            Vector3 start = transform.position;
            Vector3 back = -transform.forward;
            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                float k = t / 0.22f;
                transform.position = start + back * (0.1f * k * k);
                yield return null;
            }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (m_Board != null) m_Board.Unregister(this);
        }
    }
}
