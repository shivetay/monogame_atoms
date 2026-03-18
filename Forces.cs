using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace atoms_1
{
    internal static class Forces
    {
        // Overall strength multiplier for Coulomb interaction in this screen-space simulation.
        private const float DefaultCoulombStrength = 90000f;

        // Keep proton far more inert so electrons orbit a stable nucleus center.
        private const float DefaultProtonMass = 50000f;
        private const float DefaultElectronMass = 0.8f;

        // Velocity damping factor to simulate resistance (drag).
        private const float DefaultDrag = 2.1f;

        // Apply stronger proton damping to avoid nucleus drifting/jumping.
        private const float ProtonDragFactor = 1.4f;

        // Bohr radius in meters (ground-state hydrogen orbital radius).
        private const float BohrRadiusMeters = 5.29177210903e-11f;

        // Conversion scale from simulation pixels to meters.
        // Larger value shrinks physical radii in screen-space so more shells fit.
        private const float MetersPerPixel = 1.5e-11f;

        // Derived Bohr radius in screen-space units.
        private const float BohrRadiusPixels = BohrRadiusMeters / MetersPerPixel;

        // Clamp for maximum displayed shell radius so outer electrons do not hit walls easily.
        private const float MaxOrbitRadiusPixels = 120f;

        // Base radius and step spacing for school-style shell rendering.
        private const float BaseShellRadiusPixels = 12f;
        private const float ShellRadiusStepPixels = 20f;

        // Prevent electrons from visually collapsing into the proton core.
        private const float MinimumElectronProtonDistancePixels = 24f;

        // Safety epsilon for normalization/division.
        private const float MinDistance = 0.0001f;

        // Multiplier for visible electron orbit speed (1.0 = baseline circular-orbit speed in this simulation scale).
        private const float DefaultElectronOrbitSpeedFactor = 1.15f;

        // How quickly electron tangential speed is nudged toward target orbit speed.
        private const float OrbitSpeedAdjustment = 0.55f;

        // Simple shell model using the chemistry capacity sequence 2, 8, 18, 32, ...
        private static readonly int[] ShellCapacities = [2, 8, 18, 32, 50, 72];

        // Additional stabilizers for placing multiple electrons on the same shell.
        private const float ShellRadiusSpringStrength = 14f;
        private const float ShellAngleBalanceStrength = 10f;
        private const float ElectronRepulsionStrength = 2200f;
        private const float BaseShellAngularSpeed = 1.0f;
        private const float ShellTangentialSpeedAdjustment = 5.0f;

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

            // Use Bohr radius and game-friendly core exclusion as lower bound for force calculations.
            float minOrbitDistance = MathF.Max(BohrRadiusPixels, MinimumElectronProtonDistancePixels);
            float effectiveDistance = MathF.Max(actualDistance, minOrbitDistance);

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

            // Keep at least minimum separation from proton core.
            Vector2 afterStep = protonPosition - electronPosition;
            float afterDistance = MathF.Max(afterStep.Length(), MinDistance);
            if (afterDistance < minOrbitDistance)
            {
                Vector2 correctionDirection = afterStep / afterDistance;
                float penetration = minOrbitDistance - afterDistance;

                float invMassSum = (1f / electronMass) + (1f / protonMass);
                electronPosition -= correctionDirection * penetration * ((1f / electronMass) / invMassSum);
                protonPosition += correctionDirection * penetration * ((1f / protonMass) / invMassSum);

                electronVelocity *= 0.95f;
                protonVelocity *= 0.95f;

                float relativeSpeedAlongNormal = Vector2.Dot(electronVelocity - protonVelocity, correctionDirection);
                if (relativeSpeedAlongNormal < 0f)
                {
                    Vector2 impulse = correctionDirection * relativeSpeedAlongNormal;
                    electronVelocity -= impulse;
                }
            }
        }

        /// <summary>
        /// Distributes electrons into chemistry-inspired shells around the proton center
        /// and applies balancing forces so electrons on the same shell stay separated.
        /// </summary>
        public static void HandleElectronRepulsion(IList<Electron> electrons, IList<Proton> protons, float deltaTime, float simulationTime)
        {
            if (electrons.Count == 0 || protons.Count == 0 || deltaTime <= 0f)
            {
                return;
            }

            Vector2 nucleusCenter = GetNucleusCenter(protons);

            List<Electron> assignedElectrons = electrons
                .Where(electron => electron.LayerPrincipalNumber.HasValue)
                .ToList();

            if (assignedElectrons.Count > 0)
            {
                foreach (var shellGroup in assignedElectrons
                    .GroupBy(electron => electron.LayerPrincipalNumber!.Value)
                    .OrderBy(group => group.Key))
                {
                    int principalNumber = shellGroup.Key;
                    List<Electron> shellElectrons = shellGroup
                        .OrderBy(electron => electron.LayerSlot ?? int.MaxValue)
                        .ToList();

                    float targetRadius = GetShellRadiusFromPrincipalNumber(principalNumber);
                    float angularSpeed = GetShellAngularSpeedFromPrincipalNumber(principalNumber);
                    float rotatingOffset = (simulationTime * angularSpeed) + ((principalNumber - 1) * 0.65f);

                    ApplyShellBalancing(shellElectrons, nucleusCenter, targetRadius, rotatingOffset, angularSpeed, deltaTime);
                    ApplyShellRepulsion(shellElectrons, deltaTime);
                }
            }

            List<Electron> unassignedElectrons = electrons
                .Where(electron => !electron.LayerPrincipalNumber.HasValue)
                .ToList();

            // Fallback for electrons without explicit shell assignment.
            // Keep ordering stable by list order to prevent shell hopping/jitter.
            int shellIndex = 0;
            int start = 0;
            while (start < unassignedElectrons.Count)
            {
                int shellCapacity = GetShellCapacity(shellIndex);
                List<Electron> shellElectrons = unassignedElectrons
                    .Skip(start)
                    .Take(shellCapacity)
                    .ToList();

                float targetRadius = GetShellRadius(shellIndex);
                float angularSpeed = GetShellAngularSpeed(shellIndex);
                float rotatingOffset = (simulationTime * angularSpeed) + (shellIndex * 0.65f);

                ApplyShellBalancing(shellElectrons, nucleusCenter, targetRadius, rotatingOffset, angularSpeed, deltaTime);
                ApplyShellRepulsion(shellElectrons, deltaTime);

                start += shellElectrons.Count;
                shellIndex++;
            }
        }

        private static void ApplyShellBalancing(IList<Electron> shellElectrons, Vector2 nucleusCenter, float targetRadius, float rotatingOffset, float angularSpeed, float deltaTime)
        {
            if (shellElectrons.Count == 0)
            {
                return;
            }

            float angleStep = MathF.Tau / shellElectrons.Count;

            for (int i = 0; i < shellElectrons.Count; i++)
            {
                Electron electron = shellElectrons[i];
                int slotIndex = Math.Max((electron.LayerSlot ?? (i + 1)) - 1, 0);
                float targetAngle = rotatingOffset + (angleStep * slotIndex);
                Vector2 targetRadialDirection = new Vector2(MathF.Cos(targetAngle), MathF.Sin(targetAngle));
                Vector2 tangent = new Vector2(-targetRadialDirection.Y, targetRadialDirection.X);
                Vector2 offset = electron.Position - nucleusCenter;
                float distance = offset.Length();
                float actualAngle = distance > MinDistance
                    ? MathF.Atan2(offset.Y, offset.X)
                    : targetAngle;

                Vector2 radialDirection = distance > MinDistance
                    ? offset / distance
                    : targetRadialDirection;

                float radialError = targetRadius - distance;
                float angularError = WrapAngle(targetAngle - actualAngle);
                float currentTangentialSpeed = Vector2.Dot(electron.Velocity, tangent);
                float targetTangentialSpeed = angularSpeed * targetRadius;
                float tangentialSpeedError = targetTangentialSpeed - currentTangentialSpeed;

                electron.Velocity += radialDirection * radialError * ShellRadiusSpringStrength * deltaTime;
                electron.Velocity += tangent * tangentialSpeedError * ShellTangentialSpeedAdjustment * deltaTime;

                if (shellElectrons.Count > 1)
                {
                    electron.Velocity += tangent * angularError * targetRadius * ShellAngleBalanceStrength * deltaTime;
                }
            }
        }

        private static void ApplyShellRepulsion(IList<Electron> shellElectrons, float deltaTime)
        {
            for (int i = 0; i < shellElectrons.Count - 1; i++)
            {
                for (int j = i + 1; j < shellElectrons.Count; j++)
                {
                    Electron firstElectron = shellElectrons[i];
                    Electron secondElectron = shellElectrons[j];
                    Vector2 separation = secondElectron.Position - firstElectron.Position;
                    float distance = MathF.Max(separation.Length(), MinDistance);
                    Vector2 direction = separation / distance;
                    float minimumSpacing = firstElectron.RenderRadius + secondElectron.RenderRadius;
                    float effectiveDistance = MathF.Max(distance, minimumSpacing);
                    float forceMagnitude = ElectronRepulsionStrength / (effectiveDistance * effectiveDistance);
                    Vector2 deltaVelocity = direction * (forceMagnitude / DefaultElectronMass) * deltaTime;

                    firstElectron.Velocity -= deltaVelocity;
                    secondElectron.Velocity += deltaVelocity;
                }
            }
        }

        private static Vector2 GetNucleusCenter(IList<Proton> protons)
        {
            Vector2 total = Vector2.Zero;

            foreach (Proton proton in protons)
            {
                total += proton.Position;
            }

            return total / protons.Count;
        }

        private static int GetShellCapacity(int shellIndex)
        {
            if (shellIndex < ShellCapacities.Length)
            {
                return ShellCapacities[shellIndex];
            }

            int shellNumber = shellIndex + 1;
            return 2 * shellNumber * shellNumber;
        }

        private static float GetShellRadius(int shellIndex)
        {
            int principalNumber = shellIndex + 1;
            float radius = BaseShellRadiusPixels + (principalNumber * ShellRadiusStepPixels);
            return MathF.Min(radius, MaxOrbitRadiusPixels);
        }

        private static float GetShellAngularSpeed(int shellIndex)
        {
            float shellNumber = shellIndex + 1;
            return BaseShellAngularSpeed / MathF.Sqrt(shellNumber);
        }

        private static float GetShellRadiusFromPrincipalNumber(int principalNumber)
        {
            float clampedPrincipalNumber = MathF.Max(principalNumber, 1);
            float radius = BaseShellRadiusPixels + (clampedPrincipalNumber * ShellRadiusStepPixels);
            return MathF.Min(radius, MaxOrbitRadiusPixels);
        }

        private static float GetShellAngularSpeedFromPrincipalNumber(int principalNumber)
        {
            float shellNumber = MathF.Max(principalNumber, 1);
            return BaseShellAngularSpeed / MathF.Sqrt(shellNumber);
        }

        private static float WrapAngle(float angle)
        {
            while (angle <= -MathF.PI)
            {
                angle += MathF.Tau;
            }

            while (angle > MathF.PI)
            {
                angle -= MathF.Tau;
            }

            return angle;
        }
    }
}
