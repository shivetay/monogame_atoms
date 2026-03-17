using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;

namespace atoms_1
{
    /// <summary>
    /// Represents a neutron particle (neutral charge) used for visual completeness in the simulation.
    /// </summary>
    internal class Neutron : Particel
    {
        private const double NeutronRadius = 0.8e-15;
        private const float NeutronVisualRadius = 12.0f;

        /// <summary>
        /// Creates a neutron at the given position and color.
        /// </summary>
        public Neutron(int _, GraphicsDevice graphicsDevice, Vector2 particelPosition, Color color)
            : base(NeutronRadius, NeutronVisualRadius, graphicsDevice, particelPosition, color)
        {
        }
    }
}
