using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace atoms_1
{
    /// <summary>
    /// Provides force and movement calculations for charged particles.
    /// </summary>
    internal static class Forces
    {
        // Overall strength multiplier for Coulomb interaction in this screen-space simulation.
        private const float DefaultCoulombStrength = 70000f;

        // Relative masses used to make proton movement much slower than electron movement.
        // Slightly reduced proton mass lets protons drift a bit more.
        private const float DefaultProtonMass = 1200f;
        // Slightly reduced electron mass increases electron responsiveness/speed.
        private const float DefaultElectronMass = 0.8f;

        // Velocity damping factor to simulate resistance (drag).
        private const float DefaultDrag = 1.5f;

        // Proton experiences less resistance so it keeps moving longer.
        private const float ProtonDragFactor = 0.08f;

        // Bohr radius in meters (ground-state hydrogen orbital radius).
        private const float BohrRadiusMeters = 5.29177210903e-11f;

        // Conversion scale from simulation pixels to meters.
        // 1 px = 1e-12 m => Bohr radius is ~52.9 px in this simulation.
        private const float MetersPerPixel = 1e-12f;

        // Derived Bohr radius in screen-space units.
        private const float BohrRadiusPixels = BohrRadiusMeters / MetersPerPixel;

        // Safety epsilon for normalization/division.
        private const float MinDistance = 0.0001f;

        // Multiplier for visible electron orbit speed (1.0 = baseline circular-orbit speed in this simulation scale).
        private const float DefaultElectronOrbitSpeedFactor = 2.3f;

        // How quickly electron tangential speed is nudged toward target orbit speed.
        private const float OrbitSpeedAdjustment = 1.2f;

        /// <summary>
        /// Applies Coulomb force between one electron and one proton,
        /// then updates both velocity and position with drag resistance.
        /// The pair is prevented from collapsing below the Bohr-radius distance.
        /// </summary>
        /// <param name="electronPosition">Current electron position (updated in-place).</param>
        /// <param name="electronVelocity">Current electron velocity (updated in-place).</param>
        /// <param name="protonPosition">Current proton position (updated in-place).</param>
        /// <param name="protonVelocity">Current proton velocity (updated in-place).</param>
        /// <param name="deltaTime">Frame time step in seconds.</param>
        /// <param name="electronCharge">Electron charge value (default: -1).</param>
        /// <param name="protonCharge">Proton charge value (default: +1).</param>
        /// <param name="electronMass">Electron mass used for acceleration calculation.</param>
        /// <param name="protonMass">Proton mass used for acceleration calculation.</param>
        /// <param name="coulombStrength">Simulation scale factor for Coulomb force.</param>
        /// <param name="drag">Resistance factor applied as exponential damping.</param>
        /// <param name="electronOrbitSpeedFactor">Multiplier applied to target electron tangential speed to control visible spin.</param>
        public static void ApplyElectronProtonMotion(
            ref Vector2 electronPosition,
            ref Vector2 electronVelocity,
            ref Vector2 protonPosition,
            ref Vector2 protonVelocity,
            float deltaTime,
            float electronCharge = -1f,
            float protonCharge = 1f,
            float electronMass = DefaultElectronMass,
            float protonMass = DefaultProtonMass,
            float coulombStrength = DefaultCoulombStrength,
            float drag = DefaultDrag,
            float electronOrbitSpeedFactor = DefaultElectronOrbitSpeedFactor)
        {
            // Build a direction from electron -> proton.
            Vector2 fromElectronToProton = protonPosition - electronPosition;
            float actualDistance = MathF.Max(fromElectronToProton.Length(), MinDistance);
            Vector2 direction = fromElectronToProton / actualDistance;

            // Use Bohr radius as lower bound for force calculations.
            float effectiveDistance = MathF.Max(actualDistance, BohrRadiusPixels);

            // Opposite signs attract, same signs repel.
            float sign = electronCharge * protonCharge < 0f ? 1f : -1f;

            // Coulomb force magnitude: F = k * |q1*q2| / r^2.
            float forceMagnitude = coulombStrength * MathF.Abs(electronCharge * protonCharge) / (effectiveDistance * effectiveDistance);

            // Equal and opposite force vectors for the two particles.
            Vector2 forceOnElectron = direction * forceMagnitude * sign;
            Vector2 forceOnProton = -forceOnElectron;

            // Convert force to acceleration (a = F / m) with tiny lower bound to avoid division by zero.
            Vector2 electronAcceleration = forceOnElectron / MathF.Max(electronMass, MinDistance);
            Vector2 protonAcceleration = forceOnProton / MathF.Max(protonMass, MinDistance);

            // Update velocities using the current frame's acceleration.
            electronVelocity += electronAcceleration * deltaTime;
            protonVelocity += protonAcceleration * deltaTime;

            // Lightly nudge tangential speed so electron orbit is more visible while remaining physically motivated.
            Vector2 tangent = new Vector2(-direction.Y, direction.X);
            float currentTangential = Vector2.Dot(electronVelocity - protonVelocity, tangent);
            if (currentTangential < 0f)
            {
                tangent = -tangent;
                currentTangential = -currentTangential;
            }

            float targetTangential = MathF.Sqrt(
                coulombStrength * MathF.Abs(electronCharge * protonCharge) /
                MathF.Max(electronMass * effectiveDistance, MinDistance)) * MathF.Max(electronOrbitSpeedFactor, 0f);

            float tangentialError = targetTangential - currentTangential;
            Vector2 tangentialDeltaV = tangent * tangentialError * OrbitSpeedAdjustment * deltaTime;

            electronVelocity += tangentialDeltaV;
            protonVelocity -= tangentialDeltaV * (electronMass / MathF.Max(protonMass, MinDistance));

            // Apply exponential damping to simulate movement resistance.
            float damping = MathF.Exp(-MathF.Max(drag, 0f) * deltaTime);
            float protonDamping = MathF.Exp(-MathF.Max(drag * ProtonDragFactor, 0f) * deltaTime);
            electronVelocity *= damping;
            protonVelocity *= protonDamping;

            // Update positions from final velocities.
            electronPosition += electronVelocity * deltaTime;
            protonPosition += protonVelocity * deltaTime;

            // Keep at least Bohr-radius separation.
            Vector2 afterStep = protonPosition - electronPosition;
            float afterDistance = MathF.Max(afterStep.Length(), MinDistance);
            if (afterDistance < BohrRadiusPixels)
            {
                Vector2 correctionDirection = afterStep / afterDistance;
                float penetration = BohrRadiusPixels - afterDistance;

                float invElectronMass = 1f / MathF.Max(electronMass, MinDistance);
                float invProtonMass = 1f / MathF.Max(protonMass, MinDistance);
                float invMassSum = invElectronMass + invProtonMass;

                float electronShare = invElectronMass / invMassSum;
                float protonShare = invProtonMass / invMassSum;

                electronPosition -= correctionDirection * penetration * electronShare;
                protonPosition += correctionDirection * penetration * protonShare;

                // Remove inward velocity component to reduce jitter at the Bohr limit.
                float relativeSpeedAlongNormal = Vector2.Dot(electronVelocity - protonVelocity, correctionDirection);
                if (relativeSpeedAlongNormal > 0f)
                {
                    Vector2 impulse = correctionDirection * relativeSpeedAlongNormal;
                    electronVelocity -= impulse * electronShare;
                    protonVelocity += impulse * protonShare;
                }
            }
        }
    }
}
