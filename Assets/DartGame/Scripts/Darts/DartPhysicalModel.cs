using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Mass properties and aerodynamic description of a dart, derived by integrating the real part geometry.
    /// Axial coordinate s is measured from the tip point towards the flight (metres unless stated otherwise).
    /// </summary>
    public class DartPhysicalModel
    {
        public struct AeroElement
        {
            /// <summary>Axial position relative to the centre of mass, positive towards the tip (m).</summary>
            public float Offset;
            /// <summary>Reference area for the normal force (m²).</summary>
            public float NormalArea;
            /// <summary>Normal force slope per radian (linear regime).</summary>
            public float NormalSlope;
            /// <summary>Cross-flow drag coefficient (applied with sin²α).</summary>
            public float CrossflowCd;
            /// <summary>Axial drag area Cd*A (m²).</summary>
            public float AxialCdA;
        }

        public float Mass;             // kg, complete dart
        public float TipMass;
        public float BarrelMass;
        public float ShaftMass;
        public float FlightMass;
        public float Length;           // m, tip to end of flight
        public float CenterOfMass;     // m from the tip
        public float InertiaTransverse; // kg m² about the CoM
        public float InertiaAxial;
        public float MaxRadius;        // m (barrel)
        public float TipEnd, BarrelEnd, ShaftEnd, FlightStart; // m from tip
        public float FlightWingArea;   // m², one wing
        public float FlightSemiSpan;   // m
        public float FlightCentroid;   // m from tip
        public AeroElement[] Elements;

        /// <summary>Weight as it is printed on the box: barrel plus point (grams).</summary>
        public float NominalWeightGrams => (BarrelMass + TipMass) * 1000f;
        public float TotalWeightGrams => Mass * 1000f;

        /// <summary>Static margin: distance between centre of mass and aerodynamic centre, relative to length.</summary>
        public float Stability
        {
            get
            {
                float num = 0f, den = 0f;
                foreach (var e in Elements)
                {
                    float k = e.NormalArea * e.NormalSlope;
                    num += k * e.Offset;
                    den += k;
                }
                float cp = den > 0f ? num / den : 0f; // relative to CoM, negative = behind
                return -cp / Mathf.Max(0.01f, Length);
            }
        }

        public float DragArea
        {
            get
            {
                float a = 0f;
                foreach (var e in Elements) a += e.AxialCdA;
                return a;
            }
        }

        public const float AirDensity = 1.204f;

        public static DartPhysicalModel Compute(DartDesign d)
        {
            var m = new DartPhysicalModel();
            const float ds = 0.05f; // mm integration step

            // Accumulate in grams and millimetres, convert at the end.
            double mass = 0, moment = 0, second = 0, discInertia = 0, axial = 0;
            double tipMass = 0, barrelMass = 0, shaftMass = 0;

            float tipLen = d.tipLength;
            float barrelStart = tipLen;
            float barrelEnd = barrelStart + d.barrelLength;
            float shaftEnd = barrelEnd + d.shaftLength;

            void Add(double dm, double s, double r, ref double bucket)
            {
                mass += dm;
                moment += dm * s;
                second += dm * s * s;
                discInertia += dm * r * r * 0.25;
                axial += dm * r * r * 0.5;
                bucket += dm;
            }

            // Steel point (visible part + part pressed into the barrel).
            for (float s = ds * 0.5f; s < tipLen + DartProfiles.TipHiddenLength; s += ds)
            {
                float r = s < tipLen ? DartProfiles.TipRadius(d, s) : DartProfiles.TipShankRadius;
                double dm = DartCatalog.SteelDensity * Mathf.PI * r * r * ds / 1000.0; // mg -> g
                Add(dm, s, r, ref tipMass);
            }

            // Barrel with the point hole at the front and the thread hole at the back.
            float rho = DartCatalog.Density(d.barrelMaterial);
            float maxR = 0f;
            for (float x = ds * 0.5f; x < d.barrelLength; x += ds)
            {
                float r = DartProfiles.BarrelRadius(d, x);
                maxR = Mathf.Max(maxR, DartProfiles.BarrelBaseRadius(d, x));
                float hole = 0f;
                if (x < DartProfiles.TipHiddenLength) hole = DartProfiles.TipShankRadius;
                else if (x > d.barrelLength - DartProfiles.RearThreadDepth) hole = DartProfiles.RearThreadRadius;
                double area = Mathf.PI * (r * r - hole * hole);
                double dm = rho * area * ds / 1000.0;
                double rEff = Mathf.Sqrt((r * r + hole * hole));
                Add(dm, barrelStart + x, rEff, ref barrelMass);
            }

            // Shaft incl. the thread that sits inside the barrel.
            float rhoShaft = DartCatalog.Density(d.shaftMaterial);
            float fill = d.shaftMaterial == ShaftMaterial.Nylon ? 0.78f : 1f;
            for (float x = -DartProfiles.RearThreadDepth + 1f; x < d.shaftLength; x += ds)
            {
                double area;
                float rOuter;
                if (x < 0f)
                {
                    // 2BA thread (aluminium insert for carbon/nylon shafts is approximated by the shaft material).
                    rOuter = DartProfiles.RearThreadRadius - 0.1f;
                    area = Mathf.PI * rOuter * rOuter * 0.85f;
                }
                else
                {
                    rOuter = DartProfiles.ShaftRadius(d, x);
                    float rIn = DartProfiles.ShaftInnerRadius(d, x);
                    area = Mathf.PI * (rOuter * rOuter - rIn * rIn);
                    if (x > d.shaftLength - 10f) area *= 0.8f; // flight slots
                }
                double dm = rhoShaft * area * fill * ds / 1000.0;
                Add(dm, barrelEnd + x, rOuter, ref shaftMass);
            }
            if (d.shaftMaterial == ShaftMaterial.Carbon)
            {
                // Aluminium top that holds the flight.
                double dm = 0.14;
                Add(dm, shaftEnd - 4f, 2.4f, ref shaftMass);
            }

            // Flight: four wings of PET film.
            DartProfiles.FlightWingProperties(d.flightShape, out float wingArea, out Vector2 wingCentroid, out float semiSpan);
            float flightStart = shaftEnd - DartProfiles.FlightInsert;
            float flightLen = DartProfiles.FlightLength(d.flightShape);
            double flightMass = 4.0 * wingArea * (d.flightMicron / 1000f) * DartCatalog.FlightDensity / 1000.0;
            {
                double s = flightStart + wingCentroid.x;
                mass += flightMass;
                moment += flightMass * s;
                second += flightMass * s * s;
                // Wing mass is spread radially: average r² of a plate ~ (centroid height)² + spread.
                double r2 = wingCentroid.y * wingCentroid.y * 1.3;
                discInertia += flightMass * r2 * 0.5; // half of the wings lie in any transverse plane
                axial += flightMass * r2;
            }

            double cg = moment / mass;
            double iT = second - mass * cg * cg + discInertia;

            m.Mass = (float)(mass / 1000.0);
            m.TipMass = (float)(tipMass / 1000.0);
            m.BarrelMass = (float)(barrelMass / 1000.0);
            m.ShaftMass = (float)(shaftMass / 1000.0);
            m.FlightMass = (float)(flightMass / 1000.0);
            m.CenterOfMass = (float)(cg / 1000.0);
            m.InertiaTransverse = (float)(iT * 1e-9);  // g mm² -> kg m²
            m.InertiaAxial = (float)(axial * 1e-9);
            m.Length = (flightStart + flightLen) / 1000f;
            m.MaxRadius = maxR / 1000f;
            m.TipEnd = tipLen / 1000f;
            m.BarrelEnd = barrelEnd / 1000f;
            m.ShaftEnd = shaftEnd / 1000f;
            m.FlightStart = flightStart / 1000f;
            m.FlightWingArea = wingArea * 1e-6f;
            m.FlightSemiSpan = semiSpan / 1000f;
            m.FlightCentroid = (flightStart + wingCentroid.x) / 1000f;

            m.Elements = BuildAero(d, m);
            return m;
        }

        static AeroElement[] BuildAero(DartDesign d, DartPhysicalModel m)
        {
            float cg = m.CenterOfMass;

            // Flights: slender low aspect-ratio cruciform wing (Helmbold lift slope).
            float span = 2f * m.FlightSemiSpan;
            float pairArea = 2f * m.FlightWingArea;
            float ar = pairArea > 0f ? span * span / pairArea : 1f;
            float slope = 2f * Mathf.PI * ar / (2f + Mathf.Sqrt(ar * ar + 4f));
            // Cruciform interference and the shaft carrying part of the load.
            slope *= 1.08f;
            float flightLen = DartProfiles.FlightLength(d.flightShape) / 1000f;
            float frictionCd = 0.018f; // laminar skin friction at Re ~ 1.5e4, both sides
            float edgeArea = 4f * m.FlightSemiSpan * (d.flightMicron * 1e-6f);
            float flightAxialCdA = frictionCd * 8f * m.FlightWingArea + 1.1f * edgeArea;
            // Flight centre of pressure lies slightly ahead of the area centroid for delta-like planforms.
            float flightCp = m.FlightCentroid - 0.05f * flightLen;

            var flight = new AeroElement
            {
                Offset = cg - flightCp,
                NormalArea = pairArea,
                NormalSlope = slope,
                CrossflowCd = 1.2f,
                AxialCdA = flightAxialCdA
            };

            // Barrel: slender body; normal force from cross-flow over its planform.
            float barrelLen = d.barrelLength / 1000f;
            float barrelDia = m.MaxRadius * 2f;
            float barrelMid = (m.TipEnd + m.BarrelEnd) * 0.5f;
            var barrel = new AeroElement
            {
                Offset = cg - barrelMid,
                NormalArea = Mathf.PI * m.MaxRadius * m.MaxRadius,
                NormalSlope = 2f,
                CrossflowCd = 1.1f * (barrelLen * barrelDia) / Mathf.Max(1e-8f, Mathf.PI * m.MaxRadius * m.MaxRadius),
                AxialCdA = 0.42f * Mathf.PI * m.MaxRadius * m.MaxRadius + 0.006f * Mathf.PI * barrelDia * barrelLen
            };

            // Point.
            float tipLen = d.tipLength / 1000f;
            float tipDia = DartProfiles.TipShankRadius * 2f / 1000f;
            var tip = new AeroElement
            {
                Offset = cg - tipLen * 0.55f,
                NormalArea = tipLen * tipDia,
                NormalSlope = 0f,
                CrossflowCd = 1.1f,
                AxialCdA = 0.006f * Mathf.PI * tipDia * tipLen
            };

            // Shaft.
            float shaftLen = d.shaftLength / 1000f;
            float shaftDia = 2f * DartProfiles.ShaftRadius(d, d.shaftLength * 0.5f) / 1000f;
            var shaft = new AeroElement
            {
                Offset = cg - (m.BarrelEnd + m.ShaftEnd) * 0.5f,
                NormalArea = shaftLen * shaftDia,
                NormalSlope = 0f,
                CrossflowCd = 1.1f,
                AxialCdA = 0.006f * Mathf.PI * shaftDia * shaftLen
            };

            return new[] { flight, barrel, tip, shaft };
        }
    }
}
