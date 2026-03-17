using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;

namespace atoms_1
{
    public class Game1 : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private List<Particel> _particels;
        private List<Electron> _electrons;
        private List<Proton> _protons;

        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
        }

        protected override void Initialize()
        {
            _particels = new List<Particel>();
            _electrons = new List<Electron>();
            _protons = new List<Proton>();
            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            _electrons.Add(new Electron(1, GraphicsDevice, new Vector2(390, 40), Color.Blue));
            //_electrons.Add(new Electron(2, GraphicsDevice, new Vector2(180, 120), Color.CornflowerBlue));
            //_electrons.Add(new Electron(3, GraphicsDevice, new Vector2(260, 260), Color.DodgerBlue));
            //_electrons.Add(new Electron(4, GraphicsDevice, new Vector2(340, 180), Color.LightBlue));
            //_electrons.Add(new Electron(5, GraphicsDevice, new Vector2(470, 150), Color.SkyBlue));
            //_electrons.Add(new Electron(6, GraphicsDevice, new Vector2(560, 280), Color.RoyalBlue));

            _protons.Add(new Proton(1, GraphicsDevice, new Vector2(400, 40), Color.White));
            //_protons.Add(new Proton(2, GraphicsDevice, new Vector2(500, 90), Color.LightGray));
            //_protons.Add(new Proton(3, GraphicsDevice, new Vector2(300, 70), Color.Gainsboro));
            //_protons.Add(new Proton(4, GraphicsDevice, new Vector2(620, 160), Color.Silver));
            //_protons.Add(new Proton(5, GraphicsDevice, new Vector2(420, 300), Color.WhiteSmoke));
            //_protons.Add(new Proton(6, GraphicsDevice, new Vector2(220, 330), Color.LightSteelBlue));

            _particels.AddRange(_electrons);
            _particels.AddRange(_protons);
            _particels.Add(new Neutron(7, GraphicsDevice, new Vector2(60, 90), Color.Teal));
        }

        protected override void Update(GameTime gameTime)
        {
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            for (int e = 0; e < _electrons.Count; e++)
            {
                for (int p = 0; p < _protons.Count; p++)
                {
                    Vector2 electronPosition = _electrons[e].Position;
                    Vector2 electronVelocity = _electrons[e].Velocity;
                    Vector2 protonPosition = _protons[p].Position;
                    Vector2 protonVelocity = _protons[p].Velocity;

                    Forces.ApplyElectronProtonMotion(
                        ref electronPosition,
                        ref electronVelocity,
                        ref protonPosition,
                        ref protonVelocity,
                        dt);

                    _electrons[e].Position = electronPosition;
                    _electrons[e].Velocity = electronVelocity;
                    _protons[p].Position = protonPosition;
                    _protons[p].Velocity = protonVelocity;
                }
            }

            foreach (var particel in _particels)
            {
                particel.KeepInsideViewport();
            }

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            _spriteBatch.Begin();

            foreach (var particel in _particels)
            {
                particel.DrawParticel(_spriteBatch);
            }

            _spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}
