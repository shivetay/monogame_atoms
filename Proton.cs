using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace atoms_1
{
    /// <summary>
    /// Represents a proton particle (positive charge, high mass) used in the atom simulation.
    /// Protons are drawn larger and move more slowly than electrons.
    /// </summary>
    internal class Proton : Particel
    {
        private const double ProtonRadius = 0.84e-15;
        private const float ProtonVisualRadius = 12.0f;

        private double _mass;
        private string _charge;
        private double _radius;

        /// <summary>
        /// Creates a proton at the given position and color.
        /// </summary>
        public Proton(int v, GraphicsDevice graphicsDevice, Vector2 particelPosition, Color color) : base(ProtonRadius, ProtonVisualRadius, graphicsDevice, particelPosition, color)
        {
            _radius = ProtonRadius;
            _mass = 1.67262192369e-27;
            _charge = "+e";
        }
    }
}
