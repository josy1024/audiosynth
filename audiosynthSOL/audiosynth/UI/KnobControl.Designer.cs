namespace audiosynth
{
    partial class KnobControl
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            if (disposing) DisposeFlash();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            // 
            // KnobControl
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.None; // D67: UiScaler grows the layout
            Name = "KnobControl";
            Size = new Size(88, 92);
            ResumeLayout(false);
        }
    }
}
