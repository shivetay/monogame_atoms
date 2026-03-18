using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using MonoGame.Extended;
using System;

namespace atoms_1
{
    /// <summary>
    /// Base class for all particle types rendered in the simulation.
    /// Stores shared state such as position, velocity, color, radius, and viewport boundary behavior.
    /// </summary>
    internal class Particel
    {
        private const float VisualScaleFactor = 1e16f;
        private const float MinVisualRadius = 4f;

        private Texture2D _shape2D;
        private Vector2 _particelPosition = new Vector2(10, 100);
        private Color _color;
        private Vector2 _velocity = new Vector2(50f, 50f);
        private double _radius;
        private float _renderRadius;
        private Viewport _viewport;

        /// <summary>
        /// Current particle position in screen-space coordinates.
        /// </summary>
        public Vector2 Position
        {
            get => _particelPosition;
            set => _particelPosition = value;
        }

        /// <summary>
        /// Current particle velocity in pixels per second.
        /// </summary>
        public Vector2 Velocity
        {
            get => _velocity;
            set => _velocity = value;
        }

        /// <summary>
        /// Radius used for drawing the particle.
        /// </summary>
        public float RenderRadius => _renderRadius;

        public string? LayerName { get; private set; }
        public int? LayerPrincipalNumber { get; private set; }
        public int? LayerSlot { get; private set; }

        /// <summary>
        /// Creates a particle and automatically derives visual radius from physical radius.
        /// </summary>
        public Particel(double radius, GraphicsDevice graphicsDevice, Vector2 particelPosition, Color color)
            : this(radius, MathF.Max(MinVisualRadius, (float)radius * VisualScaleFactor), graphicsDevice, particelPosition, color)
        {
        }

        /// <summary>
        /// Creates a particle with an explicit visual radius.
        /// </summary>
        public Particel(double radius, float renderRadius, GraphicsDevice graphicsDevice, Vector2 particelPosition, Color color)
        {
            _shape2D = new Texture2D(graphicsDevice, 1, 1);
            _shape2D.SetData(new[] { Color.White });
            _particelPosition = particelPosition;
            _color = color;
            _radius = radius;
            _renderRadius = renderRadius;
            _viewport = graphicsDevice.Viewport;
        }

        /// <summary>
        /// Draws the particle as a filled circle.
        /// </summary>
        public void DrawParticel(SpriteBatch spriteBatch)
        {
            spriteBatch.DrawCircle(_particelPosition, _renderRadius, sides: 100, _color, thickness: _renderRadius);
        }

        /// <summary>
        /// Keeps the particle inside the viewport by reflecting velocity at boundaries.
        /// </summary>
        public void KeepInsideViewport()
        {
            if (_particelPosition.X + _renderRadius >= _viewport.Width)
            {
                _particelPosition.X = _viewport.Width - _renderRadius;
                _velocity.X *= -1;
            }
            else if (_particelPosition.X - _renderRadius <= 0)
            {
                _particelPosition.X = _renderRadius;
                _velocity.X *= -1;
            }

            if (_particelPosition.Y + _renderRadius >= _viewport.Height)
            {
                _particelPosition.Y = _viewport.Height - _renderRadius;
                _velocity.Y *= -1;
            }
            else if (_particelPosition.Y - _renderRadius <= 0)
            {
                _particelPosition.Y = _renderRadius;
                _velocity.Y *= -1;
            }
        }

        /// <summary>
        /// Updates particle position based on velocity and frame delta time.
        /// </summary>
        public void UpdatePostion(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _particelPosition += _velocity * dt;
            KeepInsideViewport();
        }

        public void AssignToLayer(string layerName, int principalNumber, int slot)
        {
            if (string.IsNullOrWhiteSpace(layerName))
            {
                throw new ArgumentException("Layer name must be provided.", nameof(layerName));
            }

            if (principalNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(principalNumber), "Principal number must be >= 1.");
            }

            if (slot < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), "Slot must be >= 1.");
            }

            LayerName = layerName;
            LayerPrincipalNumber = principalNumber;
            LayerSlot = slot;
        }

        public void ClearLayerAssignment()
        {
            LayerName = null;
            LayerPrincipalNumber = null;
            LayerSlot = null;
        }
    }
}
