namespace audiosynth
{
    partial class SpectrumViewer
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            // 
            // SpectrumViewer
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.None; // D67: UiScaler grows the layout
            Name = "SpectrumViewer";
            Size = new Size(320, 115);
            ResumeLayout(false);
        }
    }
}
