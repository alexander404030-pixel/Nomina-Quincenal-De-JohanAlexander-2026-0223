using System;
using System.Globalization;
using System.Windows.Forms;

namespace Nomina_quincenal
{
    public partial class Form1 : Form
    {
        // Constantes solicitadas para reglas de cálculo, tarifas y límites
        private const int HORAS_REGULARES_MAX = 88;
        private const int HORAS_MIN = 1;
        private const int HORAS_MAX = 120;
        private const double RECARGO_EXTRA = 1.35;
        private const double INCENTIVO_TRANSPORTE = 1500.0;
        private const double TASA_AFP = 0.0287;
        private const double TASA_SFS = 0.0304;

        private const double TARIFA_AUXILIAR = 180.0;
        private const double TARIFA_TECNICO = 250.0;
        private const double TARIFA_SUPERVISOR = 350.0;
        private const double TARIFA_GERENTE = 500.0;

        // Acumuladores a nivel de formulario
        private int cantidadEmpleados = 0;
        private double totalBrutoAcumulado = 0.0;
        private double totalDeduccionesAcumuladas = 0.0;
        private double totalNetoAcumulado = 0.0;

        // Formato de moneda RD$ con dos decimales
        private readonly CultureInfo culturaRD = new CultureInfo("es-DO");

        public Form1()
        {
            InitializeComponent();
        }

        // Evento Load: carga los cargos en el ComboBox y deja el formulario en su estado inicial
        private void Form1_Load(object sender, EventArgs e)
        {
            cmbCargo.Items.Clear();
            cmbCargo.Items.Add("Auxiliar");
            cmbCargo.Items.Add("Técnico");
            cmbCargo.Items.Add("Supervisor");
            cmbCargo.Items.Add("Gerente");

            ReiniciarFormulario();
        }

        // Evento Click de btnRegistrar: valida entradas, calcula pago quincenal y actualiza lista y acumuladores
        private void btnRegistrar_Click(object sender, EventArgs e)
        {
            string nombre = txtEmpleado.Text.Trim();

            // Validar nombre no vacío
            if (string.IsNullOrWhiteSpace(nombre))
            {
                MessageBox.Show("Debe ingresar el nombre del empleado.", "Validación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtEmpleado.Focus();
                return;
            }

            // Validar tipo de contrato seleccionado
            if (!rdbFijo.Checked && !rdbTemporal.Checked)
            {
                MessageBox.Show("Debe seleccionar un tipo de contrato (Fijo o Temporal).", "Validación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Validar cargo seleccionado
            if (cmbCargo.SelectedIndex < 0 || cmbCargo.SelectedItem == null)
            {
                MessageBox.Show("Debe seleccionar un cargo.", "Validación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbCargo.Focus();
                return;
            }

            // Validar horas trabajadas como entero entre 1 y 120
            if (!int.TryParse(txtHoras.Text.Trim(), out int horasTrabajadas) ||
                horasTrabajadas < HORAS_MIN || horasTrabajadas > HORAS_MAX)
            {
                MessageBox.Show($"Ingrese un número entero de horas entre {HORAS_MIN} y {HORAS_MAX}.",
                    "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHoras.Focus();
                txtHoras.SelectAll();
                return;
            }

            string cargo = cmbCargo.SelectedItem?.ToString() ?? string.Empty;
            double tarifa = ObtenerTarifa(cargo);

            // Cálculo de horas regulares (hasta 88) y horas extra (con recargo de 1.35)
            int horasRegulares = Math.Min(horasTrabajadas, HORAS_REGULARES_MAX);
            int horasExtra = Math.Max(0, horasTrabajadas - HORAS_REGULARES_MAX);

            double salarioRegular = horasRegulares * tarifa;
            double pagoExtra = horasExtra * tarifa * RECARGO_EXTRA;
            double incentivo = chkTransporte.Checked ? INCENTIVO_TRANSPORTE : 0.0;

            double bruto = salarioRegular + pagoExtra + incentivo;

            // Deducciones solo para contrato Fijo sobre (salario regular + horas extra)
            double deducciones = 0.0;
            if (rdbFijo.Checked)
            {
                deducciones = (salarioRegular + pagoExtra) * (TASA_AFP + TASA_SFS);
            }

            double neto = bruto - deducciones;

            // Agregar línea al ListBox
            lstNomina.Items.Add($"{nombre} · {cargo} · {FormatearMontoRD(neto)}");

            // Actualizar acumuladores a nivel de formulario
            cantidadEmpleados++;
            totalBrutoAcumulado += bruto;
            totalDeduccionesAcumuladas += deducciones;
            totalNetoAcumulado += neto;

            // Limpiar campos para el siguiente registro
            txtEmpleado.Clear();
            rdbFijo.Checked = false;
            rdbTemporal.Checked = false;
            cmbCargo.SelectedIndex = -1;
            txtHoras.Clear();
            chkTransporte.Checked = false;
            txtEmpleado.Focus();
        }

        // Evento Click de btnResumen: muestra los totales de la nómina si hay empleados registrados
        private void btnResumen_Click(object sender, EventArgs e)
        {
            if (cantidadEmpleados == 0)
            {
                MessageBox.Show("No hay empleados registrados para mostrar el resumen.", "Resumen",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            lblEmpleados.Text = cantidadEmpleados.ToString();
            lblBruto.Text = FormatearMontoRD(totalBrutoAcumulado);
            lblDeducciones.Text = FormatearMontoRD(totalDeduccionesAcumuladas);
            lblNeto.Text = FormatearMontoRD(totalNetoAcumulado);

            string resumen =
                $"Empleados registrados: {cantidadEmpleados}\n" +
                $"Total bruto: {FormatearMontoRD(totalBrutoAcumulado)}\n" +
                $"Total deducciones: {FormatearMontoRD(totalDeduccionesAcumuladas)}\n" +
                $"Total neto: {FormatearMontoRD(totalNetoAcumulado)}";

            MessageBox.Show(resumen, "Resumen de Nómina Quincenal",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Evento Click de btnLimpiar: restablece todos los controles y acumuladores como al iniciar
        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            ReiniciarFormulario();
        }

        // Evento Click de btnSalir: cierra la aplicación
        private void btnSalir_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        // Devuelve la tarifa por hora correspondiente al cargo seleccionado
        private double ObtenerTarifa(string cargo)
        {
            switch (cargo)
            {
                case "Auxiliar":
                    return TARIFA_AUXILIAR;
                case "Técnico":
                    return TARIFA_TECNICO;
                case "Supervisor":
                    return TARIFA_SUPERVISOR;
                case "Gerente":
                    return TARIFA_GERENTE;
                default:
                    return 0.0;
            }
        }

        // Formatea cualquier monto en RD$ con separador de miles y dos decimales
        private string FormatearMontoRD(double valor)
        {
            return "RD$ " + valor.ToString("#,##0.00", culturaRD);
        }

        // Restablece entradas, lista, etiquetas de resumen y acumuladores
        private void ReiniciarFormulario()
        {
            txtEmpleado.Clear();
            rdbFijo.Checked = false;
            rdbTemporal.Checked = false;
            cmbCargo.SelectedIndex = -1;
            txtHoras.Clear();
            chkTransporte.Checked = false;
            lstNomina.Items.Clear();

            cantidadEmpleados = 0;
            totalBrutoAcumulado = 0.0;
            totalDeduccionesAcumuladas = 0.0;
            totalNetoAcumulado = 0.0;

            lblEmpleados.Text = "0";
            lblBruto.Text = FormatearMontoRD(0);
            lblDeducciones.Text = FormatearMontoRD(0);
            lblNeto.Text = FormatearMontoRD(0);

            txtEmpleado.Focus();
        }

        private void lblEmpleados_Click(object sender, EventArgs e)
        {

        }

        private void lblNeto_Click(object sender, EventArgs e)
        {

        }
    }
}