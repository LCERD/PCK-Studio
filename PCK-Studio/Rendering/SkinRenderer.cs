/* Copyright (c) 2024-present miku-666
 * This software is provided 'as-is', without any express or implied
 * warranty. In no event will the authors be held liable for any damages
 * arising from the use of this software.
 * 
 * Permission is granted to anyone to use this software for any purpose,
 * including commercial applications, and to alter it and redistribute it
 * freely, subject to the following restrictions:
 * 
 * 1.The origin of this software must not be misrepresented; you must not
 *    claim that you wrote the original software. If you use this software
 *    in a product, an acknowledgment in the product documentation would be
 *    appreciated but is not required.
 * 2. Altered source versions must be plainly marked as such, and must not be
 *    misrepresented as being the original software.
 * 3. This notice may not be removed or altered from any source distribution.
**/
using System;
using System.Collections.Generic;
using System.Diagnostics;
using OpenTK;
using PckStudio.Internal;
using PckStudio.Core.Extensions;
using OpenTK.Graphics.OpenGL;
using System.Windows.Forms;
using System.ComponentModel;
using System.Drawing;
using PckStudio.Properties;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Drawing.Imaging;
using System.IO;
using PckStudio.Rendering.Extension;
using PckStudio.Rendering.Texture;
using PckStudio.Rendering.Shader;
using System.Linq;
using PckStudio.Core.Skin;
using PckStudio.Core;
using System.Threading;

namespace PckStudio.Rendering
{
    internal partial class SkinRenderer : SceneViewport
    {
        /// <summary>
        /// The visible Texture on the renderer
        /// </summary>
        /// <returns>The visible Texture</returns>
        [Description("The current skin texture")]
        [Category("Appearance")]
        public Image Texture
        {
            get => _skinImage;
            set
            {
                var args = new TextureChangingEventArgs(value);
                Events[nameof(TextureChanging)]?.DynamicInvoke(this, args);
                OnTextureChanging(this, args);
                if (!args.Cancel)
                {
                    _skinImage = value;
                }
            }
        }

        [Description("The current cape texture")]
        [Category("Appearance")]
        public Image CapeTexture
        {
            get => _capeImage;
            set
            {
                var args = new TextureChangingEventArgs(value);
                Events[nameof(CapeTextureChanging)]?.DynamicInvoke(this, args);
                OnCapeTextureChanging(this, args);
                if (!args.Cancel)
                {
                    _capeImage = value;
                }
            }
        }

        [Description("The Color used for outlines")]
        [Category("Appearance")]
        public Color GuideLineColor { get; set; }

        [Description("The Color used for highlighting selected cube")]
        [Category("Appearance")]
        public Color HighlightlingColor { get; set; } = Color.Aqua;

        public bool showSelectedBoundingBox = true;

        public int SelectedIndex
        {
            get => selectedIndices.Length > 0 ? selectedIndices[0] : -1;
            set
            {
                if (selectedIndices.Length <= 0)
                    selectedIndices = new int[1];
                selectedIndices[0] = value;
                if (CenterOnSelect)
                    CenterSelectedObject();
            }
        }

        public int[] SelectedIndices
        {
            get => selectedIndices;
            set
            {
                selectedIndices = value;
                if (CenterOnSelect)
                    CenterSelectedObject();
            }
        }
        public bool FlipCustomBoxSouths { get; set; } = false;
        public bool CenterOnSelect { get; set; } = false;
        public bool ShowBoundingBox { get; set; }
        public SkinArmorFlags ShowArmorMask
        {
            get;
            set
            {
                field = value;

                // set box armor visibility appropriately
                head.HandleArmorFlags(ShowArmorMask);
                waist.HandleArmorFlags(ShowArmorMask);
                bodyArmor.HandleArmorFlags(ShowArmorMask);
                belt.HandleArmorFlags(ShowArmorMask);
                body.HandleArmorFlags(ShowArmorMask);
                rightArm.HandleArmorFlags(ShowArmorMask);
                rightArmArmor.HandleArmorFlags(ShowArmorMask);
                leftArm.HandleArmorFlags(ShowArmorMask);
                leftArmArmor.HandleArmorFlags(ShowArmorMask);
                rightLeg.HandleArmorFlags(ShowArmorMask);
                rightLegging.HandleArmorFlags(ShowArmorMask);
                rightSock.HandleArmorFlags(ShowArmorMask);
                rightBoot.HandleArmorFlags(ShowArmorMask);
                leftLeg.HandleArmorFlags(ShowArmorMask);
                leftLegging.HandleArmorFlags(ShowArmorMask);
                leftSock.HandleArmorFlags(ShowArmorMask);
                leftBoot.HandleArmorFlags(ShowArmorMask);
            }
        }
        public bool ShowTools { get; set; } = false;
        public bool Animate { get; set; } = true;
        public bool RenderCape { get; set; } = true;
        public bool ShowGuideLines
        {
            get => guidelineMode != GuidelineMode.None;
            set
            {
                if (value)
                {
                    guidelineMode = GuidelineMode.Cubical;
                    return;
                }
                guidelineMode = GuidelineMode.None;
            }
        }

        [Description("Event that gets fired when the skin texture is changing")]
        [Category("Property Chnaged")]
        [Browsable(true)]
        public event EventHandler<TextureChangingEventArgs> TextureChanging
        {
            add => Events.AddHandler(nameof(TextureChanging), value);
            remove => Events.RemoveHandler(nameof(TextureChanging), value);
        }

        [Description("Event that gets fired when the cape texture is changing")]
        [Category("Property Chnaged")]
        [Browsable(true)]
        public event EventHandler<TextureChangingEventArgs> CapeTextureChanging
        {
            add => Events.AddHandler(nameof(CapeTextureChanging), value);
            remove => Events.RemoveHandler(nameof(CapeTextureChanging), value);
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public SkinANIM ANIM
        {
            get => _anim;
            set
            {
                _anim = value;
                OnANIMUpdate();
            }
        }

        public ObservableCollection<SkinBOX> ModelData { get; }
    
        /// <summary>
        /// Captures the currently displayed frame
        /// </summary>
        /// <returns>Image of the cameras current view</returns>
        // TODO: add thumbnail size argument
        public Image GetThumbnail()
        {
            Bitmap bmp = new Bitmap(Width, Height);
            BitmapData data = bmp.LockBits(ClientRectangle, ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

            GL.Finish();
            GL.ReadPixels(0, 0, Width, Height, OpenTK.Graphics.OpenGL.PixelFormat.Bgra, PixelType.UnsignedByte, data.Scan0);
            bmp.UnlockBits(data);
            bmp.RotateFlip(RotateFlipType.RotateNoneFlipY);
            return bmp;
        }

        private enum GuidelineMode
        {
            None = -1,
            Cubical,
            Skeleton
        };

        private GuidelineMode guidelineMode { get; set; } = GuidelineMode.None;
        private int[] selectedIndices = Array.Empty<int>();
        private BoundingBox _skinBounds;

        public Size TextureSize { get; private set; } = new Size(64, 64);
        public Vector2 TillingFactor => new Vector2(1f / TextureSize.Width, 1f / TextureSize.Height);
        private const float OverlayScale = 0.25f;

        private VertexBufferLayout plainColorVertexBufferLayout;

        private SkinANIM _anim;
        private Image _skinImage;
        private Image _capeImage;
        private Texture2D skinTexture;
        private Texture2D capeTexture;
        private Texture2D armorTexture;
        private Texture2D toolsTexture;
        private DrawContext _cubicalDrawContext;
        private DrawContext _skeletonDrawContext;
        private DrawContext _groundDrawContext;

        private DrawContext _skyboxRenderBuffer;
        private CubeTexture _skyboxTexture;

        private Dictionary<string, CubeMeshCollection> meshStorage;
        private Dictionary<string, CubeMeshCollection> offsetSpecificMeshStorage;
        
        private CubeMesh cape;
        
        private CubeMeshCollection head;
        private CubeMeshCollection body;
        private CubeMeshCollection rightArm;
        private CubeMeshCollection leftArm;
        private CubeMeshCollection rightLeg;
        private CubeMeshCollection leftLeg;
        private CubeMeshCollection tool0;
        private CubeMeshCollection tool1;
        private CubeMeshCollection bodyArmor;
        private CubeMeshCollection waist;
        private CubeMeshCollection belt;
        private CubeMeshCollection rightArmArmor;
        private CubeMeshCollection leftArmArmor;
        private CubeMeshCollection rightLegging;
        private CubeMeshCollection leftLegging;
        private CubeMeshCollection rightSock;
        private CubeMeshCollection leftSock;
        private CubeMeshCollection rightBoot;
        private CubeMeshCollection leftBoot;

        private float animationCurrentRotationAngle;
        private float animationRotationSpeed = 16f;
        private float animationMaxAngleInDegrees = 5f;

        private bool showWireFrame = false;
        public bool autoInflateOverlayParts;

        private const float defaultArmRotation = 5f;

        private Matrix4 RightArmMatrix => Matrix4.CreateFromAxisAngle(Vector3.UnitZ, MathHelper.DegreesToRadians(defaultArmRotation));
        private Matrix4 LeftArmMatrix => Matrix4.CreateFromAxisAngle(Vector3.UnitZ, MathHelper.DegreesToRadians(-defaultArmRotation));

        private static Vector3[] cubeVertices = new Vector3[]
        {
            // front
            new Vector3(-1.0f, -1.0f,  1.0f),
            new Vector3( 1.0f, -1.0f,  1.0f),
            new Vector3( 1.0f,  1.0f,  1.0f),
            new Vector3(-1.0f,  1.0f,  1.0f),
            // back
            new Vector3(-1.0f, -1.0f, -1.0f),
            new Vector3( 1.0f, -1.0f, -1.0f),
            new Vector3( 1.0f,  1.0f, -1.0f),
            new Vector3(-1.0f,  1.0f, -1.0f)
        };

        private bool initialized = false;

        public SkinRenderer() : base(fov: 60f)
        {
            InitializeSkinData();
            InitializeCapeData();
            meshStorage = new Dictionary<string, CubeMeshCollection>()
            {
                { "HEAD", head },
                { "BODY", body },
                { "ARM0", rightArm },
                { "ARM1", leftArm },
                { "LEG0", rightLeg },
                { "LEG1", leftLeg },

                { "HEADWEAR", head },
                { "JACKET"  , body },
                { "SLEEVE0" , rightArm },
                { "SLEEVE1" , leftArm },
                { "PANTS0"  , rightLeg },
                { "PANTS1"  , leftLeg },

                { "WAIST"  , waist },
                { "LEGGING0"  , rightLegging},
                { "LEGGING1"  , leftLegging},
                { "SOCK0"  , rightSock},
                { "SOCK1"  , leftSock},
                { "BOOT0"  , rightBoot},
                { "BOOT1"  , leftBoot},
                { "ARMARMOR0", rightArmArmor },
                { "ARMARMOR1", leftArmArmor },
                { "BODYARMOR"  , bodyArmor },
                { "BELT"  , belt },
            };
            CalculateSkinBounds();
            InitializeArmorData();
            InitializeCamera();
            InitializeComponent();

            ANIM ??= new SkinANIM(SkinAnimMask.MODERN_WIDE_MODEL);
            ModelData = new ObservableCollection<SkinBOX>();
            ModelData.CollectionChanged += ModelData_CollectionChanged;
        }

        public void Initialize()
        {
            if (initialized)
                Debug.Fail("Already Initialized!");
            InitializeShaders();
            Renderer.SetClearColor(BackColor);
            GLErrorCheck();
            initialized = true;
        }

        private const float DefaultCameraDistance = 64f;
        private void InitializeCamera()
        {
            Camera.Distance = DefaultCameraDistance;
            Camera.FocalPoint = head.GetCenter(0);
        }

        private void InitializeSkinData()
        {
            head ??= new CubeMeshCollection("Head", GameConstants.SkinHeadTranslation.ToOpenTKVector(), GameConstants.SkinHeadPivot.ToOpenTKVector());
            head.AddNamed("DefaultHead", new(-4, -8, -4), new(8, 8, 8), new(0, 0));
            head.AddNamed("DefaultHeadOverlay", new(-4, -8, -4), new(8, 8, 8), new(32, 0), OverlayScale * 2);
            
            body ??= new CubeMeshCollection("Body", GameConstants.SkinBodyTranslation.ToOpenTKVector(), GameConstants.SkinBodyPivot.ToOpenTKVector());
            body.AddNamed("DefaultBody",new(-4, 0, -2), new(8, 12, 4), new(16, 16));
            body.AddNamed("DefaultBodyOverlay", new(-4, 0, -2), new(8, 12, 4), new(16, 32), OverlayScale);

            waist ??= new CubeMeshCollection("Waist", GameConstants.SkinBodyTranslation.ToOpenTKVector(), GameConstants.SkinBodyPivot.ToOpenTKVector());
            bodyArmor ??= new CubeMeshCollection("Body Armor", GameConstants.SkinBodyTranslation.ToOpenTKVector(), GameConstants.SkinBodyPivot.ToOpenTKVector());
            belt ??= new CubeMeshCollection("Belt", GameConstants.SkinBodyTranslation.ToOpenTKVector(), GameConstants.SkinBodyPivot.ToOpenTKVector());

            rightArm ??= new CubeMeshCollection("Right Arm", GameConstants.SkinRightArmTranslation.ToOpenTKVector(), GameConstants.SkinRightArmPivot.ToOpenTKVector());
            rightArm.AddNamed("DefaultRightArm",new(-3, -2, -2), new(4, 12, 4), new(40, 16));
            rightArm.AddNamed("DefaultRightArmOverlay", new(-3, -2, -2), new(4, 12, 4), new(40, 32), OverlayScale);

            rightArmArmor ??= new CubeMeshCollection("Right Arm Armor", GameConstants.SkinRightArmTranslation.ToOpenTKVector(), GameConstants.SkinRightArmPivot.ToOpenTKVector());

            leftArm ??= new CubeMeshCollection("Left Arm", GameConstants.SkinLeftArmTranslation.ToOpenTKVector(), GameConstants.SkinLeftArmPivot.ToOpenTKVector());
            leftArm.AddNamed("DefaultLeftArm",new(-1, -2, -2), new(4, 12, 4), new(32, 48));
            leftArm.AddNamed("DefaultLeftArmOverlay", new(-1, -2, -2), new(4, 12, 4), new(48, 48), inflate: OverlayScale);

            leftArmArmor ??= new CubeMeshCollection("Left Arm Armor", GameConstants.SkinLeftArmTranslation.ToOpenTKVector(), GameConstants.SkinLeftArmPivot.ToOpenTKVector());

            rightLeg ??= new CubeMeshCollection("Right Leg", GameConstants.SkinRightLegTranslation.ToOpenTKVector(), GameConstants.SkinRightLegPivot.ToOpenTKVector());
            rightLeg.AddNamed("DefaultRightLeg",new(-2, 0, -2), new(4, 12, 4), new(0, 16));
            rightLeg.AddNamed("DefaultRightLegOverlay", new(-2, 0, -2), new(4, 12, 4), new(0, 32), OverlayScale);

            rightLegging ??= new CubeMeshCollection("Right Legging", GameConstants.SkinRightLegTranslation.ToOpenTKVector(), GameConstants.SkinRightLegPivot.ToOpenTKVector());
            rightSock ??= new CubeMeshCollection("Right Sock", GameConstants.SkinRightLegTranslation.ToOpenTKVector(), GameConstants.SkinRightLegPivot.ToOpenTKVector());
            rightBoot ??= new CubeMeshCollection("Right Boot", GameConstants.SkinRightLegTranslation.ToOpenTKVector(), GameConstants.SkinRightLegPivot.ToOpenTKVector());

            leftLeg ??= new CubeMeshCollection("Left Leg", GameConstants.SkinLeftLegTranslation.ToOpenTKVector(), GameConstants.SkinLeftLegPivot.ToOpenTKVector());
            leftLeg.AddNamed("DefaultLeftLeg",new(-2, 0, -2), new(4, 12, 4), new(16, 48));
            leftLeg.AddNamed("DefaultLeftLegOverlay", new(-2, 0, -2), new(4, 12, 4), new(0, 48), OverlayScale);

            leftLegging ??= new CubeMeshCollection("Left Legging", GameConstants.SkinLeftLegTranslation.ToOpenTKVector(), GameConstants.SkinLeftLegPivot.ToOpenTKVector());
            leftSock ??= new CubeMeshCollection("Left Sock", GameConstants.SkinLeftLegTranslation.ToOpenTKVector(), GameConstants.SkinLeftLegPivot.ToOpenTKVector());
            leftBoot ??= new CubeMeshCollection("Left Boot", GameConstants.SkinLeftLegTranslation.ToOpenTKVector(), GameConstants.SkinLeftLegPivot.ToOpenTKVector());
        }

        private void InitializeCapeData()
        {
            cape ??= new CubeMesh(new Cube(new(5, 0, 3), new(10, 16, 1), new(0, 0), 0f, false, false, 0));
        }

        private void InitializeArmorData()
        {
            const float armorInflation = 1.0f;
            const float armorLayer2Inflation = 0.5f;

            var helmet = new CubeMeshCollection("HELMET");
            helmet.Add(new(-4, -8, -4), new(8, 8, 8), new(0, 0), inflate: armorInflation);

            var chest = new CubeMeshCollection("CHEST");
            chest.Add(new(-4, 0, -2), new(8, 12, 4), new(16, 16), inflate: armorInflation);

            var shoulder0 = new CubeMeshCollection("SHOULDER0", rightArm.Translation, rightArm.Pivot);
            shoulder0.Add(new(-3, -2, -2), new(4, 12, 4), new(40, 16), inflate: armorInflation);

            var shoulder1 = new CubeMeshCollection("SHOULDER1", leftArm.Translation, leftArm.Pivot);
            shoulder1.Add(new(-1, -2, -2), new(4, 12, 4), new(40, 16), inflate: armorInflation, mirrorTexture: true);
            
            var waist = new CubeMeshCollection("WAIST");
            waist.Add(new(-4, 0, -2), new(8, 12, 4), new(16, 48), inflate: armorLayer2Inflation + 0.01f);

            var pants0 = new CubeMeshCollection("PANTS0", rightLeg.Translation, rightLeg.Pivot);
            pants0.Add(new(-2, 0, -2), new(4, 12, 4), new(0, 48), inflate: armorLayer2Inflation);
            
            var pants1 = new CubeMeshCollection("PANTS1", leftLeg.Translation, leftLeg.Pivot);
            pants1.Add(new(-2, 0, -2), new(4, 12, 4), new(0, 48), inflate: armorLayer2Inflation, mirrorTexture: true);

            var boot0 = new CubeMeshCollection("BOOT0", rightLeg.Translation, rightLeg.Pivot);
            boot0.Add(new(-2, 0, -2), new(4, 12, 4), new(0, 16), inflate: armorInflation);
            
            var boot1 = new CubeMeshCollection("BOOT1", leftLeg.Translation, leftLeg.Pivot);
            boot1.Add(new(-2, 0, -2), new(4, 12, 4), new(0, 16), inflate: armorInflation, mirrorTexture: true);

            // Tool boxes handled by UpdateANIM method - May
            tool0 = new CubeMeshCollection("TOOL0", rightArm.Translation, rightArm.Pivot);
            tool0.Add(new(0), new(0), new(0));
            tool1 = new CubeMeshCollection("TOOL1", leftArm.Translation, leftArm.Pivot);
            tool1.Add(new(0), new(0), new(0));

            offsetSpecificMeshStorage = new Dictionary<string, CubeMeshCollection>
            {
                { helmet.Name, helmet },
                { chest.Name, chest },
                { shoulder0.Name, shoulder0 },
                { shoulder1.Name, shoulder1 },
                { waist.Name, waist },
                { pants0.Name, pants0 },
                { pants1.Name, pants1 },
                { boot0.Name, boot0 },
                { boot1.Name, boot1 },
                { tool0.Name, tool0 },
                { tool1.Name, tool1 },
            };
        }

        private void InitializeShaders()
        {
            plainColorVertexBufferLayout = new VertexBufferLayout();
            plainColorVertexBufferLayout.Add(ShaderDataType.Float3);
            plainColorVertexBufferLayout.Add(ShaderDataType.Float4);
            
            // Skin shader
            {
                var cubeShader = ShaderProgram.Create(
                    new ShaderSource(ShaderType.VertexShader, Resources.texturedCubeVertexShader),
                    new ShaderSource(ShaderType.FragmentShader, Resources.texturedCubeFragmentShader),
                    new ShaderSource(ShaderType.GeometryShader, Resources.texturedCubeGeometryShader)
                    );
                cubeShader.Bind();
                cubeShader.SetUniform1("Texture", 0);
                cubeShader.Validate();
                AddShader("CubeShader", cubeShader);
                GLErrorCheck();

                armorTexture = new Texture2D();
                armorTexture.PixelFormat = OpenTK.Graphics.OpenGL.PixelFormat.Bgra;
                armorTexture.InternalPixelFormat = PixelInternalFormat.Rgba8;
                armorTexture.MinFilter = TextureMinFilter.Nearest;
                armorTexture.MagFilter = TextureMagFilter.Nearest;
                armorTexture.WrapS = TextureWrapMode.Repeat;
                armorTexture.WrapT = TextureWrapMode.Repeat;
                armorTexture.SetTexture(Resources.armor);
                GLErrorCheck();

                toolsTexture = new Texture2D();
                toolsTexture.PixelFormat = OpenTK.Graphics.OpenGL.PixelFormat.Bgra;
                toolsTexture.InternalPixelFormat = PixelInternalFormat.Rgba8;
                toolsTexture.MinFilter = TextureMinFilter.Nearest;
                toolsTexture.MagFilter = TextureMagFilter.Nearest;
                toolsTexture.WrapS = TextureWrapMode.Repeat;
                toolsTexture.WrapT = TextureWrapMode.Repeat;
                toolsTexture.SetTexture(Resources.tools);
                GLErrorCheck();

                capeTexture = new Texture2D();
                capeTexture.PixelFormat = OpenTK.Graphics.OpenGL.PixelFormat.Bgra;
                capeTexture.InternalPixelFormat = PixelInternalFormat.Rgba8;
                capeTexture.MinFilter = TextureMinFilter.Nearest;
                capeTexture.MagFilter = TextureMagFilter.Nearest;
                capeTexture.WrapS = TextureWrapMode.Repeat;
                capeTexture.WrapT = TextureWrapMode.Repeat;
                GLErrorCheck();

                skinTexture = new Texture2D();
                skinTexture.PixelFormat = OpenTK.Graphics.OpenGL.PixelFormat.Bgra;
                skinTexture.InternalPixelFormat = PixelInternalFormat.Rgba8;
                skinTexture.MinFilter = TextureMinFilter.Nearest;
                skinTexture.MagFilter = TextureMagFilter.Nearest;
                skinTexture.WrapS = TextureWrapMode.Repeat;
                skinTexture.WrapT = TextureWrapMode.Repeat;
                
                GLErrorCheck();
            }

            // Skybox shader
            {
                var skyboxVAO = new VertexArray();
                var skyboxVBO = new VertexBuffer();
                skyboxVBO.SetData(cubeVertices);
                var vboLayout = new VertexBufferLayout();
                vboLayout.Add(ShaderDataType.Float3);
                skyboxVAO.AddBuffer(skyboxVBO, vboLayout);
                var skybocIBO = IndexBuffer.Create(
                    // front
                    0, 1, 2,
                    2, 3, 0,
                    // right
                    1, 5, 6,
                    6, 2, 1,
                    // back
                    7, 6, 5,
                    5, 4, 7,
                    // left
                    4, 0, 3,
                    3, 7, 4,
                    // bottom
                    4, 5, 1,
                    1, 0, 4,
                    // top
                    3, 2, 6,
                    6, 7, 3);

                _skyboxRenderBuffer = new DrawContext(skyboxVAO, skybocIBO, PrimitiveType.Triangles);

                var skyboxShader = ShaderProgram.Create(Resources.skyboxVertexShader, Resources.skyboxFragmentShader);
                skyboxShader.Bind();
                skyboxShader.SetUniform1("skybox", 0);
                skyboxShader.SetUniform1("brightness", 0.8f);
                skyboxShader.Validate();
                AddShader("SkyboxShader", skyboxShader);

                _skyboxTexture = new CubeTexture();
                _skyboxTexture.InternalPixelFormat = PixelInternalFormat.Rgb8;
                _skyboxTexture.PixelFormat = OpenTK.Graphics.OpenGL.PixelFormat.Bgra;
                _skyboxTexture.MinFilter = TextureMinFilter.Linear;
                _skyboxTexture.MagFilter = TextureMagFilter.Linear;

                _skyboxTexture.WrapS = TextureWrapMode.ClampToEdge;
                _skyboxTexture.WrapT = TextureWrapMode.ClampToEdge;
                _skyboxTexture.WrapR = TextureWrapMode.ClampToEdge;

                string customSkyboxFilepath = Path.Combine(Program.AppData, "skybox.png");
                using Image skyboxImage = File.Exists(customSkyboxFilepath)
                    ? Image.FromFile(customSkyboxFilepath)
                    : Resources.DefaultSkyTexture;
                _skyboxTexture.SetTexture(skyboxImage);
                GLErrorCheck();
            }

            // Plain color shader
            {
                var lineShader = ShaderProgram.Create(Resources.plainColorVertexShader, Resources.plainColorFragmentShader);
                lineShader.Bind();
                lineShader.SetUniform4("BlendColor", Color.WhiteSmoke);
                lineShader.SetUniform1("Intensity", 0.5f);
                lineShader.Validate();
                AddShader("PlainColorShader", lineShader);

                // Cubical draw context
                {
                    VertexArray lineVAO = new VertexArray();

                    void AddOutline(BoundingBox boundingBox, ref List<ColorVertex> vertices, ref List<int> indices)
                    {
                        int offset = vertices.Count;
                        vertices.AddRange(Addon.BoundingBox.GetVertices().Select(vert => new ColorVertex(Vector3.TransformPosition(vert.Position, boundingBox.GetTransform()), vert.Color)));
                        indices.AddRange(Addon.BoundingBox.GetIndecies().Select(i => i + offset));
                    }

                    List<ColorVertex> vertices = new List<ColorVertex>(8 * 6);
                    List<int> indices = new List<int>(24 * 6);
                    AddOutline(head.GetCubeBoundingBox(0), ref vertices, ref indices);
                    AddOutline(body.GetCubeBoundingBox(0), ref vertices, ref indices);
                    AddOutline(rightArm.GetCubeBoundingBox(0), ref vertices, ref indices);
                    AddOutline(leftArm.GetCubeBoundingBox(0), ref vertices, ref indices);
                    AddOutline(rightLeg.GetCubeBoundingBox(0), ref vertices, ref indices);
                    AddOutline(leftLeg.GetCubeBoundingBox(0), ref vertices, ref indices);
                    VertexBuffer buffer = new VertexBuffer();
                    buffer.SetData(vertices.ToArray());
                    lineVAO.AddBuffer(buffer, plainColorVertexBufferLayout);
                    lineVAO.Bind();

                    _cubicalDrawContext = new DrawContext(lineVAO, IndexBuffer.Create(indices.ToArray()), PrimitiveType.Lines);
                }

                GLErrorCheck();

                // Skeleton draw context
                {
                    VertexArray lineVAO = new VertexArray();
                    Vector3 bodyCenterTop = body.GetFaceCenter(0, Cube.Face.Top);
                    Vector3 bodyCenterBottom = body.GetFaceCenter(0, Cube.Face.Bottom);
                    ColorVertex[] data = [
                        new ColorVertex(head.GetFaceCenter(0, Cube.Face.Top)),
                        new ColorVertex(bodyCenterBottom),
                    
                        new ColorVertex(rightArm.GetFaceCenter(0, Cube.Face.Bottom)),
                        new ColorVertex(rightArm.GetFaceCenter(0, Cube.Face.Top)),
                        new ColorVertex(rightArm.GetFaceCenter(0, Cube.Face.Top)),
                        new ColorVertex(leftArm.GetFaceCenter(0, Cube.Face.Top)),

                        new ColorVertex(leftArm.GetFaceCenter(0, Cube.Face.Bottom)),
                        new ColorVertex(leftArm.GetFaceCenter(0, Cube.Face.Top)),

                        new ColorVertex(rightLeg.GetFaceCenter(0, Cube.Face.Bottom)),
                        new ColorVertex(rightLeg.GetFaceCenter(0, Cube.Face.Top)),
                        new ColorVertex(rightLeg.GetFaceCenter(0, Cube.Face.Top)),
                        new ColorVertex(leftLeg.GetFaceCenter(0, Cube.Face.Top)),
                        
                        new ColorVertex(leftLeg.GetFaceCenter(0, Cube.Face.Bottom)),
                        new ColorVertex(leftLeg.GetFaceCenter(0, Cube.Face.Top)),
                    ];
                    VertexBuffer buffer = new VertexBuffer();
                    buffer.SetData(data);
                    lineVAO.AddBuffer(buffer, plainColorVertexBufferLayout);
                    lineVAO.Bind();

                    _skeletonDrawContext = new DrawContext(lineVAO, buffer.GenIndexBuffer(), PrimitiveType.Lines);
                }

                // Ground plane draw context
                {
                    Vector3 center = Vector3.Zero;
                    Color planeColor = Color.CadetBlue;

                    ColorVertex[] vertices = [
                        new ColorVertex(new Vector3(center.X + 1f, 0f, center.Z + 1f), planeColor),
                        new ColorVertex(new Vector3(center.X - 1f, 0f, center.Z + 1f), planeColor),
                        new ColorVertex(new Vector3(center.X - 1f, 0f, center.Z - 1f), planeColor),
                        new ColorVertex(new Vector3(center.X + 1f, 0f, center.Z - 1f), planeColor),
                        ];
                    var planeVAO = new VertexArray();
                    VertexBuffer buffer = new VertexBuffer();
                    buffer.SetData(vertices);
                    planeVAO.AddBuffer(buffer, plainColorVertexBufferLayout);

                    _groundDrawContext = new DrawContext(planeVAO, buffer.GenIndexBuffer(), PrimitiveType.Quads);
                }

                GLErrorCheck();
            }
        }

        private DrawContext GetGuidelineDrawContext()
        {
            return guidelineMode == GuidelineMode.Skeleton ? _skeletonDrawContext : _cubicalDrawContext;
        }

        protected virtual void OnTextureChanging(object sender, TextureChangingEventArgs e)
        {
            if (e.NewTexture is null)
                e.Cancel = true;
            
            if (e.Cancel)
                return;
            skinTexture.SetTexture(e.NewTexture);
            GLErrorCheck();
        }

        protected virtual void OnCapeTextureChanging(object sender, TextureChangingEventArgs e)
        {
            if (e.NewTexture is null)
                e.Cancel = true;
            
            if (e.Cancel)
                return;
            capeTexture.SetTexture(e.NewTexture);
            GLErrorCheck();
        }

        public void SetPartOffset(SkinPartOffset offset)
        {
            SetPartOffset(offset.Type, offset.Value);
        }

        public void SetPartOffset(string name, float value)
        {
            if (!SkinPartOffset.ValidModelOffsetTypes.Contains(name))
            {
                Trace.TraceWarning($"{name} is not a valid offset.");
                return;
            }
            bool offsetSpecific = offsetSpecificMeshStorage.ContainsKey(name);
            if (!meshStorage.ContainsKey(name) && !offsetSpecific)
            {
                Trace.TraceError($"[{nameof(SetPartOffset)}]: '{name}' is not inside {nameof(meshStorage)} or {nameof(offsetSpecificMeshStorage)}");
                return;
            }
            if (offsetSpecific)
            {
                offsetSpecificMeshStorage[name].Offset = Vector3.UnitY * value;
                return;
            }
            meshStorage[name].Offset = Vector3.UnitY * value;
            CalculateSkinBounds();
        }

        internal void ResetOffsets()
        {
            foreach (var key in meshStorage.Keys.ToArray())
            {
                meshStorage[key].Offset = Vector3.Zero;
            }
            foreach (var key in offsetSpecificMeshStorage.Keys.ToArray())
            {
                offsetSpecificMeshStorage[key].Offset = Vector3.Zero;
            }
            CalculateSkinBounds();
        }

        internal IEnumerable<SkinPartOffset> GetOffsets()
        {
            foreach (KeyValuePair<string, CubeMeshCollection> mesh in meshStorage)
            {
                if (SkinPartOffset.ValidModelOffsetTypes.Contains(mesh.Key) && mesh.Value.Offset.Y != 0f)
                    yield return new SkinPartOffset(mesh.Key, mesh.Value.Offset.Y);
            }
            foreach (KeyValuePair<string, CubeMeshCollection> offsetmesh in offsetSpecificMeshStorage)
            {
                if (offsetmesh.Value.Offset.Y != 0f)
                    yield return new SkinPartOffset(offsetmesh.Key, offsetmesh.Value.Offset.Y);
            }
            yield break;
        }

        private void ModelData_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // TODO: dont re-initialize everytime..
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    if (e.NewItems[0] is SkinBOX addedBox)
                    {
                        AddCustomModelPart(addedBox);
                    }
                    break;
                case NotifyCollectionChangedAction.Reset:
                case NotifyCollectionChangedAction.Remove:
                case NotifyCollectionChangedAction.Replace:
                    ReInitialzeSkinData();
                    goto default;
                case NotifyCollectionChangedAction.Move:
                    break;
                default:
                    break;
            }
            CalculateSkinBounds();
        }

        private void CalculateSkinBounds()
        {
            _skinBounds = meshStorage.Values.Select(item => item.GetBounds(Matrix4.Identity)).GetEnclosingBoundingBox();
        }

        private void AddCustomModelPart(SkinBOX skinBox)
        {
            if (!meshStorage.ContainsKey(skinBox.Type))
            {
                Trace.TraceWarning("[{0}@{1}] Invalid BOX Type: '{2}'", nameof(SkinRenderer), nameof(AddCustomModelPart), skinBox.Type);
                return;
            }

            CubeMeshCollection cubeMesh = meshStorage[skinBox.Type];
            cubeMesh.AddSkinBox(skinBox, autoInflateOverlayParts && skinBox.IsOverlayPart() ? skinBox.Type == "HEADWEAR" ? OverlayScale * 2 : OverlayScale : 0f, FlipCustomBoxSouths);
        }

        private void OnANIMUpdate()
        {
            head.SetVisible(0, !ANIM.GetFlag(SkinAnimFlag.HEAD_DISABLED));
            head.SetVisible(1, !ANIM.GetFlag(SkinAnimFlag.HEADWEAR_DISABLED));
            
            body.SetVisible(0, !ANIM.GetFlag(SkinAnimFlag.TORSO_DISABLED));
            rightArm.SetVisible(0, !ANIM.GetFlag(SkinAnimFlag.RIGHT_ARM_DISABLED));
            leftArm.SetVisible(0, !ANIM.GetFlag(SkinAnimFlag.LEFT_ARM_DISABLED));
            rightLeg.SetVisible(0, !ANIM.GetFlag(SkinAnimFlag.RIGHT_LEG_DISABLED));
            leftLeg.SetVisible(0, !ANIM.GetFlag(SkinAnimFlag.LEFT_LEG_DISABLED));

            bool slim = ANIM.GetFlag(SkinAnimFlag.SLIM_MODEL);
            bool modern = slim || ANIM.GetFlag(SkinAnimFlag.MODERN_WIDE_MODEL);

            head.ReplaceCube(0, new(-4, -8, -4), new(8, 8, 8), new(0, 0), flipZMapping: modern);
            head.ReplaceCube(1, new(-4, -8, -4), new(8, 8, 8), new(32, 0), OverlayScale * 2, flipZMapping: modern);

            body.ReplaceCube(0, new(-4, 0, -2), new(8, 12, 4), new(16, 16), flipZMapping: modern);
            body.ReplaceCube(1, new(-4, 0, -2), new(8, 12, 4), new(16, 32), OverlayScale, flipZMapping: modern);

            tool0.ReplaceCube(0, new(slim ? -0.75f : -1.75f, -5.35f, -18.35f), new(0, 16, 16), new(0, -16));
            tool1.ReplaceCube(0, new(slim ? 0.75f : 1.75f, -5.35f, -18.35f), new(0, 16, 16), new(0, -16));

            if (modern)
            {
                TextureSize = new Size(64, 64);
                body.SetVisible(1, !ANIM.GetFlag(SkinAnimFlag.JACKET_DISABLED));
                rightArm.SetVisible(1, !ANIM.GetFlag(SkinAnimFlag.RIGHT_SLEEVE_DISABLED));
                leftArm.SetVisible(1, !ANIM.GetFlag(SkinAnimFlag.LEFT_SLEEVE_DISABLED));
                rightLeg.SetVisible(1, !ANIM.GetFlag(SkinAnimFlag.RIGHT_PANTS_DISABLED));
                leftLeg.SetVisible(1, !ANIM.GetFlag(SkinAnimFlag.LEFT_PANTS_DISABLED));

                // because the south UVs are only flipped when it's a modern model, it will always be true here. -may

                int slimValue = slim ? 3 : 4;
                rightArm.ReplaceCube(0, new(slim ? -2 : -3, -2, -2), new(slimValue, 12, 4), new(40, 16), flipZMapping: true);
                rightArm.ReplaceCube(1, new(slim ? -2 : -3, -2, -2), new(slimValue, 12, 4), new(40, 32), inflate: OverlayScale, flipZMapping: true);

                leftArm.ReplaceCube(0, new(-1, -2, -2), new(slimValue, 12, 4), new(32, 48), flipZMapping: true);
                leftArm.ReplaceCube(1, new(-1, -2, -2), new(slimValue, 12, 4), new(48, 48), inflate: OverlayScale, flipZMapping: true);

                rightLeg.ReplaceCube(0, new(-2, 0, -2), new(4, 12, 4), new(0, 16), flipZMapping: true);
                leftLeg.ReplaceCube(0, new(-2, 0, -2), new(4, 12, 4), new(16, 48), flipZMapping: true);
                return;
            }

            // similarly to above, it will always be false here. -may

            TextureSize = new Size(64, 32);

            body.SetVisible(1, false);

            rightArm.ReplaceCube(0, new(-3, -2, -2), new(4, 12, 4), new(40, 16), flipZMapping: false);
            rightArm.SetVisible(1, false);
            
            leftArm.ReplaceCube(0, new(-1, -2, -2), new(4, 12, 4), new(40, 16), mirrorTexture: true, flipZMapping: false);
            leftArm.SetVisible(1, false);

            rightLeg.ReplaceCube(0, new(-2, 0, -2), new(4, 12, 4), new(0, 16), flipZMapping: false);
            rightLeg.SetVisible(1, false);
            leftLeg.ReplaceCube (0, new(-2, 0, -2), new(4, 12, 4), new(0, 16), mirrorTexture: true, flipZMapping: false);
            leftLeg.SetVisible(1, false);
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.F3:
                    showWireFrame = !showWireFrame;
                    return true;
                case Keys.R:
                    ResetCamera(head.GetCenter(0));
                    return true;
                case Keys.C:
                    CenterSelectedObject();
                    break;
            }
            return base.ProcessDialogKey(keyData);
        }

        public override void ResetCamera(Vector3 defaultPosition)
        {
            base.ResetCamera(defaultPosition);
            Camera.Distance = DefaultCameraDistance;
        }

        internal void CenterSelectedObject()
        {
            if (ModelData.IndexInRange(SelectedIndex))
            {
                SkinBOX skinBox = ModelData[SelectedIndex];
                if (!meshStorage.ContainsKey(skinBox.Type))
                {
                    Trace.TraceWarning("[{0}@{1}] Invalid BOX Type: '{2}'", nameof(SkinRenderer), nameof(CenterSelectedObject), skinBox.Type);
                    return;
                }

                CubeMeshCollection cubeMesh = meshStorage[skinBox.Type];
                Vector3 center = skinBox.ToCube().Center;
                Matrix4 camMat = (Matrix4.CreateTranslation(cubeMesh.Translation) * Matrix4.CreateTranslation(center + cubeMesh.Offset) * Matrix4.CreateScale(-1, 1, 1));
                Vector3 camPos = camMat.ExtractTranslation();
                Camera.FocalPoint = camPos;
                Camera.Distance = skinBox.Size.Length() * 2;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (DesignMode)
            {
                return;
            }

            FramebufferBegin();

            GL.Enable(EnableCap.LineSmooth);
            Matrix4 viewProjection = Camera.GetViewProjection();

            // Render Skybox
            {
                GL.DepthFunc(DepthFunction.Lequal);
                GL.DepthMask(false);
                ShaderProgram skyboxShader = GetShader("SkyboxShader");
                skyboxShader.Bind();
                _skyboxTexture.Bind();

                Matrix4 view = new Matrix4(new Matrix3(Matrix4.LookAt(Camera.WorldPosition, Camera.WorldPosition + Camera.Orientation, Camera.Up)))
                    * Matrix4.CreateRotationY(MathHelper.DegreesToRadians(Camera.Yaw))
                    * Matrix4.CreateRotationX(MathHelper.DegreesToRadians(Camera.Pitch));
                Matrix4 viewproj = view * Camera.GetProjection();
                skyboxShader.SetUniformMat4("ViewProjection", ref viewproj);
                Renderer.Draw(skyboxShader, _skyboxRenderBuffer);
                GL.DepthMask(true);
                GL.DepthFunc(DepthFunction.Less);
            }

            ShaderProgram lineShader = GetShader("PlainColorShader");

            // Render (custom) skin
            {
                GL.Enable(EnableCap.Texture2D); // Enable textures

                GL.Enable(EnableCap.Blend);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

                GL.Enable(EnableCap.AlphaTest); // Enable transparent
                GL.AlphaFunc(AlphaFunction.Greater, 0.0f);
                GL.DepthFunc(DepthFunction.Lequal);
                
                if (showWireFrame)
                    GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Line);

                Matrix4 renderTransform = Matrix4.CreateScale(1f, -1f, -1f);

                ShaderProgram cubeShader = GetShader("CubeShader");
                cubeShader.Bind();
                cubeShader.SetUniformMat4("ViewProjection", ref viewProjection);
                cubeShader.SetUniform2("TexSize", TextureSize);

                skinTexture.Bind();

                Matrix4 legRightMatrix = Matrix4.Identity;
                Matrix4 legLeftMatrix = Matrix4.Identity;
                Matrix4 armRightMatrix = Matrix4.Identity;
                Matrix4 armLeftMatrix = Matrix4.Identity;
                if (Animate)
                {
                    if (ANIM.GetFlag(SkinAnimFlag.DINNERBONE))
                    {
                        renderTransform *= Matrix4.CreateRotationZ(MathHelper.DegreesToRadians(-180f));
                        renderTransform = Matrix4.CreateTranslation(head.GetFaceCenter(0, Cube.Face.Top)) * renderTransform.Pivoted(Vector3.UnitY * 12f);
                    }

                    if (!ANIM.GetFlag(SkinAnimFlag.STATIC_ARMS))
                    {
                        armRightMatrix = Matrix4.CreateRotationX(MathHelper.DegreesToRadians(animationCurrentRotationAngle));
                        armLeftMatrix = Matrix4.CreateRotationX(MathHelper.DegreesToRadians((ANIM.GetFlag(SkinAnimFlag.SYNCED_ARMS) ? 1f : -1f) * animationCurrentRotationAngle));
                        if (ANIM.GetFlag(SkinAnimFlag.STATUE_OF_LIBERTY))
                        {
                            armRightMatrix = Matrix4.CreateRotationX(MathHelper.DegreesToRadians(-180f));
                            armLeftMatrix = Matrix4.CreateRotationX(0f);
                        }
                        if (ANIM.GetFlag(SkinAnimFlag.ZOMBIE_ARMS))
                        {
                            var rotation = Matrix4.CreateRotationX(MathHelper.DegreesToRadians(-90f));
                            armRightMatrix = rotation;
                            armLeftMatrix = rotation;
                        }
                    }

                    if (!ANIM.GetFlag(SkinAnimFlag.STATIC_LEGS))
                    {
                        legRightMatrix = Matrix4.CreateRotationX(MathHelper.DegreesToRadians((ANIM.GetFlag(SkinAnimFlag.SYNCED_LEGS) ? 1f : -1f) * animationCurrentRotationAngle));
                        legLeftMatrix = Matrix4.CreateRotationX(MathHelper.DegreesToRadians(animationCurrentRotationAngle));
                    }
                    armRightMatrix = RightArmMatrix * armRightMatrix;
                    armLeftMatrix = LeftArmMatrix * armLeftMatrix;
                }

                RenderBodyPart(cubeShader, Matrix4.Identity, renderTransform, "HEAD", "HEADWEAR", "BODY", "JACKET", "WAIST", "BODYARMOR", "BELT");
                RenderBodyPart(cubeShader, armRightMatrix, renderTransform, "ARM0", "SLEEVE0", "ARMARMOR0");
                RenderBodyPart(cubeShader, armLeftMatrix, renderTransform, "ARM1", "SLEEVE1", "ARMARMOR1");
                RenderBodyPart(cubeShader, legRightMatrix, renderTransform, "LEG0", "PANTS0", "LEGGING0", "SOCK0", "BOOT0");
                RenderBodyPart(cubeShader, legLeftMatrix, renderTransform, "LEG1", "PANTS1", "LEGGING1", "SOCK1", "BOOT1");

                if (_capeImage is not null && RenderCape)
                {
                    cubeShader.SetUniform2("TexSize", new Vector2(64, 32));
                    capeTexture.Bind();
                    
                    // disabled this for now becuase it looks odd and for some reason the cape isn't rotating fully - May
                    
                    //// Defines minimum Angle(in Degrees) of the cape
                    //float capeMinimumRotationAngle = 7.5f;
                    //// Controls how much of an angle is applied
                    //float capeRotationFactor = 0.4f;
                    //// Low value = slow movement
                    //float capeRotationSpeed = 0.02f;
                    //float capeRotation = ((float)MathHelper.RadiansToDegrees(Math.Sin(Math.Abs(animationCurrentRotationAngle) * capeRotationSpeed) * capeRotationFactor)) + capeMinimumRotationAngle;
                    //Matrix4 partMatrix = 
                    //    Matrix4.CreateRotationY(MathHelper.DegreesToRadians(180f)) *
                    //    Matrix4.CreateRotationX(MathHelper.DegreesToRadians(capeRotation));

                    Matrix4 capeMatrix = Matrix4.CreateRotationY(MathHelper.DegreesToRadians(180f));

                    RenderPart(cubeShader, cape, capeMatrix, renderTransform);
                }

                // Armor rendering
                if (!ANIM.GetFlag(SkinAnimFlag.ALL_ARMOR_DISABLED))
                {
                    armorTexture.Bind();
                    cubeShader.SetUniform2("TexSize", new Vector2(64, 64));
                    if (ShowArmorMask.GetFlag(SkinArmorFlagsFlag.HELMET) && (!ANIM.GetFlag(SkinAnimFlag.HEAD_DISABLED) || ANIM.GetFlag(SkinAnimFlag.SHOW_HEAD_ARMOR)))
                        RenderArmorPart(cubeShader, offsetSpecificMeshStorage["HELMET"], Matrix4.Identity, renderTransform, "HEAD");

                    bool chestplateEnabled = ShowArmorMask.GetFlag(SkinArmorFlagsFlag.CHESTPLATE);

                    if (chestplateEnabled && (!ANIM.GetFlag(SkinAnimFlag.TORSO_DISABLED) || ANIM.GetFlag(SkinAnimFlag.SHOW_CHESTPLATE_CENTER)))
                        RenderArmorPart(cubeShader, offsetSpecificMeshStorage["CHEST"], Matrix4.Identity, renderTransform, "BODY");

                    if (chestplateEnabled && (!ANIM.GetFlag(SkinAnimFlag.RIGHT_ARM_DISABLED) || ANIM.GetFlag(SkinAnimFlag.SHOW_CHESTPLATE_RIGHT)))
                        RenderArmorPart(cubeShader, offsetSpecificMeshStorage["SHOULDER0"], armRightMatrix, renderTransform, "ARM0");
                    
                    if (chestplateEnabled && (!ANIM.GetFlag(SkinAnimFlag.LEFT_ARM_DISABLED) || ANIM.GetFlag(SkinAnimFlag.SHOW_CHESTPLATE_LEFT)))
                        RenderArmorPart(cubeShader, offsetSpecificMeshStorage["SHOULDER1"], armLeftMatrix, renderTransform, "ARM1");

                    bool showRightLegArmor = ShowArmorMask.GetFlag(SkinArmorFlagsFlag.LEGGINGS) && (!ANIM.GetFlag(SkinAnimFlag.RIGHT_LEG_DISABLED) || ANIM.GetFlag(SkinAnimFlag.SHOW_RIGHT_LEG_ARMOR));

                    if (showRightLegArmor)
                    {
                        RenderArmorPart(cubeShader, offsetSpecificMeshStorage["PANTS0"], legRightMatrix, renderTransform, "LEG0");
                    }

                    if (ShowArmorMask.GetFlag(SkinArmorFlagsFlag.BOOTS) && (!ANIM.GetFlag(SkinAnimFlag.RIGHT_LEG_DISABLED) || ANIM.GetFlag(SkinAnimFlag.SHOW_RIGHT_LEG_ARMOR)))
                    {
                        RenderArmorPart(cubeShader, offsetSpecificMeshStorage["BOOT0"], legRightMatrix, renderTransform, "LEG0");
                    }

                    bool showLeftLegArmor = ShowArmorMask.GetFlag(SkinArmorFlagsFlag.LEGGINGS) && (!ANIM.GetFlag(SkinAnimFlag.LEFT_LEG_DISABLED) || ANIM.GetFlag(SkinAnimFlag.SHOW_LEFT_LEG_ARMOR));

                    if (showLeftLegArmor)
                    {
                        RenderArmorPart(cubeShader, offsetSpecificMeshStorage["PANTS1"], legLeftMatrix, renderTransform, "LEG1");
                    }

                    if (ShowArmorMask.GetFlag(SkinArmorFlagsFlag.BOOTS) && (!ANIM.GetFlag(SkinAnimFlag.LEFT_LEG_DISABLED) || ANIM.GetFlag(SkinAnimFlag.SHOW_LEFT_LEG_ARMOR)))
                    {
                        RenderArmorPart(cubeShader, offsetSpecificMeshStorage["BOOT1"], legLeftMatrix, renderTransform, "LEG1");
                    }

                    if (showRightLegArmor && showLeftLegArmor)
                        RenderArmorPart(cubeShader, offsetSpecificMeshStorage["WAIST"], Matrix4.Identity, renderTransform, "BODY");
                }

                if(ShowTools)
                {
                    toolsTexture.Bind();
                    cubeShader.SetUniform2("TexSize", Resources.tools.Size);

                    Matrix4 handheldRotation = Matrix4.CreateRotationX(MathHelper.DegreesToRadians(45f));

                    RenderArmorPart(cubeShader, offsetSpecificMeshStorage["TOOL0"], armRightMatrix * handheldRotation, renderTransform, "ARM0");
                    RenderArmorPart(cubeShader, offsetSpecificMeshStorage["TOOL1"], armLeftMatrix * handheldRotation, renderTransform, "ARM1");
                }

                if (showWireFrame)
                    GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);

                if (ShowGuideLines)
                {
                    GL.DepthFunc(DepthFunction.Always);
                    GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                    lineShader.Bind();
                    lineShader.SetUniformMat4("ViewProjection", ref viewProjection);
                    lineShader.SetUniformMat4("Transform", ref renderTransform);
                    lineShader.SetUniform1("Intensity", 1f);
                    lineShader.SetUniform4("BlendColor", GuideLineColor);
                    Renderer.SetLineWidth(2.5f);
                    Renderer.Draw(lineShader, GetGuidelineDrawContext());
                    Renderer.SetLineWidth(1f);
                    GL.DepthFunc(DepthFunction.Less);
                }

                BoundingBox boundingBox = GetSelectedBoundingArea();

                Matrix4 boundingBoxRenderTransform = renderTransform;

                if (SelectedIndices.Length == 1 && ModelData.IndexInRange(SelectedIndices[0]))
                {
                    SkinBOX box = ModelData[SelectedIndices[0]];

                    if (meshStorage.ContainsKey(box.Type))
                    {
                        CubeMeshCollection cubeMesh = meshStorage[box.Type];

                        Matrix4 GetGroupTransform(string type)
                        {
                            switch (type)
                            {
                                case "ARM0":
                                case "SLEEVE0":
                                    return armRightMatrix;
                                case "ARM1":
                                case "SLEEVE1":
                                    return armLeftMatrix;
                                case "LEG0":
                                case "PANTS0":
                                    return legRightMatrix;
                                case "LEG1":
                                case "PANTS1":
                                    return legLeftMatrix;
                                default:
                                    return Matrix4.Identity;
                            }
                        }
                        boundingBoxRenderTransform = GetGroupTransform(box.Type) * renderTransform;
                    }
                }

                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.SrcColor);
                if(showSelectedBoundingBox)
                    DrawBoundingBox(boundingBoxRenderTransform, boundingBox, HighlightlingColor);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                
                // Show skin bounds
                if (ShowBoundingBox)
                {
                    GL.BlendFunc(BlendingFactor.SrcColor, BlendingFactor.SrcAlpha);
                    DrawBoundingBox(renderTransform, _skinBounds, Color.BurlyWood);
                    GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                }
            }

            // Ground plane
            {
                GL.Enable(EnableCap.DepthTest);
                GL.Enable(EnableCap.AlphaTest); // Enable transparent
                GL.AlphaFunc(AlphaFunction.Always, 0.0f);
                GL.BlendFunc(BlendingFactor.DstAlpha, BlendingFactor.OneMinusSrcAlpha);
                lineShader.Bind();
                lineShader.SetUniformMat4("ViewProjection", ref viewProjection);
                lineShader.SetUniform1("Intensity", 0.5f);
                lineShader.SetUniform4("BlendColor", Color.AntiqueWhite);
                Matrix4 transform = Matrix4.CreateScale(25f) * Matrix4.CreateTranslation(new Vector3(0f, -24.1f, 0f));
                lineShader.SetUniformMat4("Transform", ref transform);
                Renderer.Draw(lineShader, _groundDrawContext);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            }

            FramebufferEnd();
        }

        private BoundingBox GetSelectedBoundingArea()
        {
            IEnumerable<BoundingBox> GetBoundingBoxesFromSelectedIndices(IEnumerable<int> selectedIndices)
            {
                foreach (var selectedIndex in selectedIndices)
                {
                    if (!ModelData.IndexInRange(selectedIndex))
                        continue;

                    SkinBOX box = ModelData[selectedIndex];

                    if (!meshStorage.ContainsKey(box.Type))
                        continue;

                    float inflate = autoInflateOverlayParts && box.IsOverlayPart() ? box.Type == "HEADWEAR" ? OverlayScale * 2 : OverlayScale : 0f;
                    Cube cube = box.ToCube(inflate);
                    CubeMeshCollection cubeMesh = meshStorage[box.Type];
                    yield return cube.GetBoundingBox(cubeMesh.GetTransform());
                }
                yield break;
            }
            return GetBoundingBoxesFromSelectedIndices(SelectedIndices).GetEnclosingBoundingBox();
        }

        private void RenderBodyPart(ShaderProgram shader, Matrix4 partsMatrix, Matrix4 globalMatrix, params string[] partNames)
        {
            foreach (var partName in partNames)
            {
                RenderPart(shader, meshStorage[partName], partsMatrix, globalMatrix);
            }
        }

        private void RenderArmorPart<T>(ShaderProgram shader, GenericMesh<T> mesh, Matrix4 partMatrix, Matrix4 globalMatrix, string parentName) where T : struct
        {
            Matrix4 transform = partMatrix * mesh.GetTransform() * globalMatrix;

            DrawMesh(mesh, shader, Matrix4.CreateTranslation(meshStorage[parentName].Offset) * transform);
        }

        private void RenderPart<T>(ShaderProgram shader, GenericMesh<T> mesh, Matrix4 partMatrix, Matrix4 globalMatrix) where T : struct
        {
            Matrix4 transform = partMatrix * mesh.GetTransform() * globalMatrix;
            DrawMesh(mesh, shader, transform);
        }

        protected override void OnUpdate(object sender, TimeSpan timestep)
        {
            base.OnUpdate(sender, timestep);
            double delta = timestep.TotalSeconds;
            if (!Animate)
                return;

            animationCurrentRotationAngle += (float)delta * animationRotationSpeed;
            animationCurrentRotationAngle = MathHelper.Clamp(animationCurrentRotationAngle, -animationMaxAngleInDegrees, animationMaxAngleInDegrees);
            if (animationCurrentRotationAngle >= animationMaxAngleInDegrees || animationCurrentRotationAngle <= -animationMaxAngleInDegrees)
                animationRotationSpeed = -animationRotationSpeed;
        }

        private void ReInitialzeSkinData()
        {
            foreach (CubeMeshCollection mesh in meshStorage.Values)
            {
                mesh.Clear();
            }

            InitializeSkinData();
            UpdateModelData();
            OnANIMUpdate();
        }

        private void UpdateModelData()
        {
            foreach (SkinBOX item in ModelData)
            {
                AddCustomModelPart(item);
            }
        }
    }
}