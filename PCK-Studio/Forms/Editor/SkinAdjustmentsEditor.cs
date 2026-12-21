using MetroFramework.Forms;
using PckStudio.Core.Skin;
using System;
using System.Windows.Forms;

namespace PckStudio.Forms.Editor
{
    public partial class SkinAdjustmentsEditor : MetroForm
    {
        public SkinANIM anim = SkinANIM.Empty;
        public SkinGameFlags gameFlags = SkinGameFlags.Empty;

        public SkinAdjustmentsEditor(Skin skin)
        {
            InitializeComponent();
            skinAdjustmentsEditorControl1.SetSkin(skin);
        }

        private void saveButton_Click(object sender, EventArgs e)
        {
            anim = skinAdjustmentsEditorControl1.GetAnim();
            gameFlags = skinAdjustmentsEditorControl1.GetGameFlags();
            DialogResult = DialogResult.OK;
        }
    }
}
