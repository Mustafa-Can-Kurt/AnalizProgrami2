namespace AnalizProgrami2
{
    partial class GrafikDagilim
    {
        /// <summary> 
        ///Gerekli tasarımcı değişkeni.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        ///Kullanılan tüm kaynakları temizleyin.
        /// </summary>
        ///<param name="disposing">yönetilen kaynaklar dispose edilmeliyse doğru; aksi halde yanlış.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Bileşen Tasarımcısı üretimi kod

        /// <summary> 
        /// Tasarımcı desteği için gerekli metot - bu metodun 
        ///içeriğini kod düzenleyici ile değiştirmeyin.
        /// </summary>
        private void InitializeComponent()
        {
            this.formsPlot1 = new ScottPlot.WinForms.FormsPlot();
            this.formsPlot2 = new ScottPlot.WinForms.FormsPlot();
            this.formsPlot3 = new ScottPlot.WinForms.FormsPlot();
            this.formsPlot4 = new ScottPlot.WinForms.FormsPlot();
            this.formsPlot5 = new ScottPlot.WinForms.FormsPlot();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.label5 = new System.Windows.Forms.Label();
            this.lblBasiklikBos = new System.Windows.Forms.Label();
            this.lblCarpiklikBos = new System.Windows.Forms.Label();
            this.lblSapmaBos = new System.Windows.Forms.Label();
            this.lblKararlilikBos = new System.Windows.Forms.Label();
            this.lblDegisimBos = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // formsPlot1
            // 
            this.formsPlot1.Location = new System.Drawing.Point(18, 44);
            this.formsPlot1.Name = "formsPlot1";
            this.formsPlot1.Size = new System.Drawing.Size(357, 245);
            this.formsPlot1.TabIndex = 0;
            //
            // formsPlot2
            //
            this.formsPlot2.Location = new System.Drawing.Point(391, 44);
            this.formsPlot2.Name = "formsPlot2";
            this.formsPlot2.Size = new System.Drawing.Size(357, 245);
            this.formsPlot2.TabIndex = 1;
            //
            // formsPlot3
            //
            this.formsPlot3.Location = new System.Drawing.Point(764, 44);
            this.formsPlot3.Name = "formsPlot3";
            this.formsPlot3.Size = new System.Drawing.Size(357, 245);
            this.formsPlot3.TabIndex = 2;
            //
            // formsPlot4
            //
            this.formsPlot4.Location = new System.Drawing.Point(578, 333);
            this.formsPlot4.Name = "formsPlot4";
            this.formsPlot4.Size = new System.Drawing.Size(357, 245);
            this.formsPlot4.TabIndex = 4;
            //
            // formsPlot5
            //
            this.formsPlot5.Location = new System.Drawing.Point(205, 333);
            this.formsPlot5.Name = "formsPlot5";
            this.formsPlot5.Size = new System.Drawing.Size(357, 245);
            this.formsPlot5.TabIndex = 3;
            //
            // label1
            //
            this.label1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.label1.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.label1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.label1.Location = new System.Drawing.Point(205, 305);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(357, 28);
            this.label1.TabIndex = 7;
            this.label1.Text = "Kararlılık Eğrisi";
            this.label1.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label2
            //
            this.label2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.label2.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.label2.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.label2.Location = new System.Drawing.Point(578, 305);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(357, 28);
            this.label2.TabIndex = 8;
            this.label2.Text = "Değişim Genliği";
            this.label2.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label3
            //
            this.label3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.label3.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.label3.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.label3.Location = new System.Drawing.Point(18, 16);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(357, 28);
            this.label3.TabIndex = 9;
            this.label3.Text = "Basıklık Katsayısı";
            this.label3.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label4
            //
            this.label4.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.label4.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.label4.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.label4.Location = new System.Drawing.Point(391, 16);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(357, 28);
            this.label4.TabIndex = 10;
            this.label4.Text = "Çarpıklık Katsayısı";
            this.label4.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // label5
            //
            this.label5.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.label5.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.label5.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.label5.Location = new System.Drawing.Point(764, 16);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(357, 28);
            this.label5.TabIndex = 11;
            this.label5.Text = "Sapma Eğrisi";
            this.label5.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblBasiklikBos
            //
            this.lblBasiklikBos.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.lblBasiklikBos.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.lblBasiklikBos.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(174)))), ((int)(((byte)(192)))));
            this.lblBasiklikBos.Location = new System.Drawing.Point(18, 44);
            this.lblBasiklikBos.Name = "lblBasiklikBos";
            this.lblBasiklikBos.Size = new System.Drawing.Size(357, 245);
            this.lblBasiklikBos.TabIndex = 12;
            this.lblBasiklikBos.Text = "Seçilmedi";
            this.lblBasiklikBos.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblBasiklikBos.Visible = false;
            //
            // lblCarpiklikBos
            //
            this.lblCarpiklikBos.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.lblCarpiklikBos.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.lblCarpiklikBos.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(174)))), ((int)(((byte)(192)))));
            this.lblCarpiklikBos.Location = new System.Drawing.Point(391, 44);
            this.lblCarpiklikBos.Name = "lblCarpiklikBos";
            this.lblCarpiklikBos.Size = new System.Drawing.Size(357, 245);
            this.lblCarpiklikBos.TabIndex = 13;
            this.lblCarpiklikBos.Text = "Seçilmedi";
            this.lblCarpiklikBos.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblCarpiklikBos.Visible = false;
            //
            // lblSapmaBos
            //
            this.lblSapmaBos.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.lblSapmaBos.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.lblSapmaBos.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(174)))), ((int)(((byte)(192)))));
            this.lblSapmaBos.Location = new System.Drawing.Point(764, 44);
            this.lblSapmaBos.Name = "lblSapmaBos";
            this.lblSapmaBos.Size = new System.Drawing.Size(357, 245);
            this.lblSapmaBos.TabIndex = 14;
            this.lblSapmaBos.Text = "Seçilmedi";
            this.lblSapmaBos.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblSapmaBos.Visible = false;
            //
            // lblKararlilikBos
            //
            this.lblKararlilikBos.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.lblKararlilikBos.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.lblKararlilikBos.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(174)))), ((int)(((byte)(192)))));
            this.lblKararlilikBos.Location = new System.Drawing.Point(205, 333);
            this.lblKararlilikBos.Name = "lblKararlilikBos";
            this.lblKararlilikBos.Size = new System.Drawing.Size(357, 245);
            this.lblKararlilikBos.TabIndex = 15;
            this.lblKararlilikBos.Text = "Seçilmedi";
            this.lblKararlilikBos.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblKararlilikBos.Visible = false;
            //
            // lblDegisimBos
            //
            this.lblDegisimBos.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(45)))), ((int)(((byte)(61)))));
            this.lblDegisimBos.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.lblDegisimBos.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(174)))), ((int)(((byte)(192)))));
            this.lblDegisimBos.Location = new System.Drawing.Point(578, 333);
            this.lblDegisimBos.Name = "lblDegisimBos";
            this.lblDegisimBos.Size = new System.Drawing.Size(357, 245);
            this.lblDegisimBos.TabIndex = 16;
            this.lblDegisimBos.Text = "Seçilmedi";
            this.lblDegisimBos.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblDegisimBos.Visible = false;
            // 
            // GrafikDagilim
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(26)))), ((int)(((byte)(32)))), ((int)(((byte)(44)))));
            this.Controls.Add(this.lblBasiklikBos);
            this.Controls.Add(this.lblCarpiklikBos);
            this.Controls.Add(this.lblSapmaBos);
            this.Controls.Add(this.lblKararlilikBos);
            this.Controls.Add(this.lblDegisimBos);
            this.Controls.Add(this.label5);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.formsPlot4);
            this.Controls.Add(this.formsPlot5);
            this.Controls.Add(this.formsPlot3);
            this.Controls.Add(this.formsPlot2);
            this.Controls.Add(this.formsPlot1);
            this.Name = "GrafikDagilim";
            this.Size = new System.Drawing.Size(1136, 595);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private ScottPlot.WinForms.FormsPlot formsPlot1;
        private ScottPlot.WinForms.FormsPlot formsPlot2;
        private ScottPlot.WinForms.FormsPlot formsPlot3;
        private ScottPlot.WinForms.FormsPlot formsPlot4;
        private ScottPlot.WinForms.FormsPlot formsPlot5;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label lblBasiklikBos;
        private System.Windows.Forms.Label lblCarpiklikBos;
        private System.Windows.Forms.Label lblSapmaBos;
        private System.Windows.Forms.Label lblKararlilikBos;
        private System.Windows.Forms.Label lblDegisimBos;
    }
}
