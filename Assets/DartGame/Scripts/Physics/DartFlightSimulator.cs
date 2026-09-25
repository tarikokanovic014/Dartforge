using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Rigid body state of a flying dart. Position is the centre of mass, the local +Z axis points to the tip.
    /// </summary>
    public struct DartState
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation;
        public Vector3 AngularMomentum;
        public float Time;
    }

    /// <summary>
    /// 6-DOF flight model of an axisymmetric dart: gravity, axial drag, normal forces on flights / barrel / shaft
    /// (linear lift slope plus cross-flow drag, valid up to large angles of attack) with the resulting pitch
    /// stiffness and damping, and gyroscopically correct rotation integration.
    /// </summary>
    public class DartFlightSimulator
    {
        public const float FixedStep = 0.0005f;
        public static readonly Vector3 Gravity = new Vector3(0f, -9.81f, 0f);

        public readonly DartPhysicalModel Model;
        public DartState State;

        /// <summary>Spin (rev/s) the flights induce at 6 m/s. Purely cosmetic, does not change the path noticeably.</summary>
        public float FlightSpinAt6 = 9f;

        public DartFlightSimulator(DartPhysicalModel model)
        {
            Model = model;
        }

        public void Reset(Vector3 comPosition, Vector3 velocity, Quaternion rotation, Vector3 angularVelocity)
        {
            State = new DartState
            {
                Position = comPosition,
                Velocity = velocity,
                Rotation = rotation,
                Time = 0f
            };
            State.AngularMomentum = AngularMomentumFromVelocity(rotation * Vector3.forward, angularVelocity);
        }

        public Vector3 Axis => State.Rotation * Vector3.forward;
        public Vector3 TipPosition => State.Position + Axis * Model.CenterOfMass;
        public Vector3 TailPosition => State.Position - Axis * (Model.Length - Model.CenterOfMass);

        public Vector3 AngularVelocity => AngularVelocityFromMomentum(Axis, State.AngularMomentum);

        /// <summary>Angle between the dart axis and its flight direction in degrees.</summary>
        public float AngleOfAttack
        {
            get
            {
                float v = State.Velocity.magnitude;
                if (v < 1e-4f) return 0f;
                return Vector3.Angle(Axis, State.Velocity);
            }
        }

        Vector3 AngularMomentumFromVelocity(Vector3 axis, Vector3 omega)
        {
            Vector3 wa = axis * Vector3.Dot(omega, axis);
            Vector3 wt = omega - wa;
            return wa * Model.InertiaAxial + wt * Model.InertiaTransverse;
        }

        Vector3 AngularVelocityFromMomentum(Vector3 axis, Vector3 L)
        {
            Vector3 la = axis * Vector3.Dot(L, axis);
            Vector3 lt = L - la;
            return la / Mathf.Max(1e-12f, Model.InertiaAxial) + lt / Mathf.Max(1e-12f, Model.InertiaTransverse);
        }

        /// <summary>Advances the simulation by exactly one fixed step.</summary>
        public void Step(float dt = FixedStep)
        {
            Vector3 axis = Axis;
            Vector3 omega = AngularVelocityFromMomentum(axis, State.AngularMomentum);

            ComputeLoads(axis, State.Velocity, omega, out Vector3 force, out Vector3 torque);

            // Cosmetic spin driven by the flights.
            float u = Vector3.Dot(State.Velocity, axis);
            float spinTarget = FlightSpinAt6 * 2f * Mathf.PI * (u / 6f);
            float spin = Vector3.Dot(omega, axis);
            torque += axis * ((spinTarget - spin) * Model.InertiaAxial / 0.12f);

            // Semi-implicit Euler.
            State.Velocity += (force / Model.Mass + Gravity) * dt;
            State.Position += State.Velocity * dt;
            State.AngularMomentum += torque * dt;

            omega = AngularVelocityFromMomentum(axis, State.AngularMomentum);
            float angle = omega.magnitude * dt;
            if (angle > 1e-9f)
            {
                var dq = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, omega / omega.magnitude);
                State.Rotation = Normalize(dq * State.Rotation);
            }
            State.Time += dt;
        }

        public void ComputeLoads(Vector3 axis, Vector3 velocity, Vector3 omega, out Vector3 force, out Vector3 torque)
        {
            force = Vector3.zero;
            torque = Vector3.zero;
            var elements = Model.Elements;
            float rho = DartPhysicalModel.AirDensity;

            for (int i = 0; i < elements.Length; i++)
            {
                var e = elements[i];
                Vector3 r = axis * e.Offset;
                Vector3 ve = velocity + Vector3.Cross(omega, r);
                float vmag = ve.magnitude;
                if (vmag < 1e-5f) continue;

                float ua = Vector3.Dot(ve, axis);
                Vector3 w = ve - axis * ua;
                float wmag = w.magnitude;
                float q = 0.5f * rho * vmag * vmag;

                Vector3 f = Vector3.zero;
                if (wmag > 1e-7f)
                {
                    float sinA = wmag / vmag;
                    float cosA = Mathf.Abs(ua) / vmag;
                    float cn = e.NormalSlope * sinA * cosA + e.CrossflowCd * sinA * sinA;
                    f -= (w / wmag) * (q * e.NormalArea * cn);
                }

                f -= axis * (0.5f * rho * Mathf.Abs(ua) * ua * e.AxialCdA);

                force += f;
                torque += Vector3.Cross(r, f);
            }
        }

        static Quaternion Normalize(Quaternion q)
        {
            float m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            if (m < 1e-9f) return Quaternion.identity;
            return new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
        }
    }

    /// <summary>Result of simulating a throw until the point reaches the board plane.</summary>
    public struct FlightPrediction
    {
        public bool Reached;
        public Vector3 TipPoint;
        public Vector3 TipVelocity;
        public Quaternion Rotation;
        public float Time;
        public float AngleOfAttack;
    }

    public static class LaunchSolver
    {
        /// <summary>Simulates an ideal throw until the tip crosses the plane z = planeZ.</summary>
        public static FlightPrediction Predict(DartPhysicalModel model, Vector3 com, Vector3 velocity, Quaternion rotation, Vector3 angularVelocity, float planeZ, float maxTime = 2.5f)
        {
            var sim = new DartFlightSimulator(model);
            sim.Reset(com, velocity, rotation, angularVelocity);
            Vector3 prevTip = sim.TipPosition;
            while (sim.State.Time < maxTime)
            {
                sim.Step();
                Vector3 tip = sim.TipPosition;
                if (tip.z >= planeZ)
                {
                    float t = (planeZ - prevTip.z) / Mathf.Max(1e-7f, tip.z - prevTip.z);
                    return new FlightPrediction
                    {
                        Reached = true,
                        TipPoint = Vector3.Lerp(prevTip, tip, t),
                        TipVelocity = sim.State.Velocity,
                        Rotation = sim.State.Rotation,
                        Time = sim.State.Time,
                        AngleOfAttack = sim.AngleOfAttack
                    };
                }
                if (sim.State.Position.y < -1f) break;
                prevTip = tip;
            }
            return new FlightPrediction { Reached = false, TipPoint = sim.TipPosition };
        }

        /// <summary>
        /// Finds the launch direction that sends a perfectly released dart from <paramref name="com"/> into
        /// <paramref name="target"/> (a point on the plane z = target.z) at the given speed.
        /// </summary>
        public static Vector3 SolveVelocity(DartPhysicalModel model, Vector3 com, Vector3 target, float speed)
        {
            Vector3 delta = target - com;
            float horizontal = new Vector2(delta.x, delta.z).magnitude;
            float yaw = Mathf.Atan2(delta.x, delta.z);
            float flightTime = horizontal / Mathf.Max(0.5f, speed);
            float drop = 0.5f * 9.81f * flightTime * flightTime;
            float pitch = Mathf.Atan2(delta.y + drop, horizontal);

            for (int iter = 0; iter < 10; iter++)
            {
                Vector3 dir = Direction(yaw, pitch);
                var p = Predict(model, com, dir * speed, Quaternion.LookRotation(dir, Vector3.up), Vector3.zero, target.z);
                if (!p.Reached)
                {
                    pitch += 0.1f;
                    continue;
                }
                Vector3 miss = p.TipPoint - target;
                if (Mathf.Abs(miss.x) < 0.0001f && Mathf.Abs(miss.y) < 0.0001f) break;
                float dist = Mathf.Max(0.3f, horizontal);
                float cos = Mathf.Cos(pitch);
                yaw -= miss.x / dist;
                pitch -= miss.y / dist * cos * cos * 0.95f;
            }
            return Direction(yaw, pitch) * speed;
        }

        public static Vector3 Direction(float yaw, float pitch)
        {
            float cp = Mathf.Cos(pitch);
            return new Vector3(Mathf.Sin(yaw) * cp, Mathf.Sin(pitch), Mathf.Cos(yaw) * cp);
        }
    }
}
