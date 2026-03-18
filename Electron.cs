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
    /// Represents an electron particle (negative charge, very low mass) used in the atom simulation.
    /// Electrons are drawn smaller and respond faster to applied forces.
    /// </summary>
    internal class Electron : Particel
    {
        private const double ElectronRadius = 2.8179403227e-15;
        private const float ElectronVisualRadius = 3.0f;

        private double _mass;
        private string _charge;
        private double _radius;

        /// <summary>
        /// Creates an electron at the given position and color.
        /// </summary>
        public Electron(int v, GraphicsDevice graphicsDevice, Vector2 particelPosition, Color color) : base(ElectronRadius, ElectronVisualRadius, graphicsDevice, particelPosition, color)
        {
            _radius = ElectronRadius;
            _mass = 9.10938291e-31;
            _charge = "-e";
        }
    }
}
