// Renderiza las vistas del recorrido en la Mac, sin compilar ni teléfono: game/unity/nbp.sh previa [filtro]
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nbp.EditorTools
{
    public static class NbpDiagnostico
    {
        const string Salida = "Builds/previa";

        /// Acercamientos para revisar muebles (coordenadas de kinder.py: x este, y arriba, z sur): dónde se para la cámara y a dónde mira.
        static readonly (string nombre, Vector3 ojo, Vector3 mira)[] Detalles =
        {
            ("d_inodoro_ninas", new(13.95f, 1.35f, 20.65f), new(13.95f, 0.3f, 19.75f)),
            ("d_inodoro_maestras", new(20.30f, 1.45f, 20.80f), new(20.02f, 0.35f, 19.75f)),
            ("d_accesible_ninos", new(11.95f, 1.62f, 21.05f), new(12.95f, 0.55f, 19.75f)),
            ("d_accesible_ninas", new(17.95f, 1.62f, 21.05f), new(18.95f, 0.55f, 19.75f)),
            ("d_accesible_maestras", new(25.15f, 1.62f, 21.15f), new(26.15f, 0.60f, 19.75f)),
            ("d_accesible_frente", new(23.6f, 1.62f, 22.9f), new(25.4f, 0.85f, 21.0f)),
            ("d_orilla_1", new(17.35f, 1.35f, 21.75f), new(17.80f, 0.95f, 21.0f)),
            ("d_orilla_2", new(18.30f, 1.35f, 21.70f), new(18.70f, 0.95f, 21.0f)),
            ("d_orilla_3", new(18.95f, 1.35f, 21.75f), new(18.60f, 0.95f, 21.0f)),
            ("d_orilla_4", new(24.15f, 1.35f, 21.75f), new(24.95f, 0.95f, 21.1f)),
            ("d_fila_ninos", new(12.8f, 1.62f, 24.3f), new(9.6f, 0.75f, 21.0f)),
            ("d_fila_ninas", new(18.8f, 1.62f, 24.3f), new(15.6f, 0.75f, 21.0f)),
            ("d_fila_maestras", new(26.0f, 1.62f, 24.3f), new(22.2f, 0.75f, 21.0f)),
            ("d_banos_norte_afuera", new(4.6f, 2.2f, 17.4f), new(14.0f, 1.4f, 20.5f)),
            ("d_papel", new(13.75f, 0.95f, 20.35f), new(14.32f, 0.55f, 20.08f)),
            ("d_lavabo_ninas", new(18.35f, 1.2f, 22.45f), new(19.15f, 0.6f, 22.05f)),
            ("d_lavabo_maestras", new(25.55f, 1.5f, 22.45f), new(26.35f, 0.85f, 22.05f)),
            ("d_bano_biblioteca", new(-23.85f, 1.6f, -2.4f), new(-25.3f, 0.6f, -3.7f)),
            ("d_pc_publico", new(-16.35f, 1.6f, -4.05f), new(-15.95f, 1.2f, -5.05f)),
            ("d_pc_mostrador", new(-15.5f, 1.6f, -6.1f), new(-15.95f, 1.15f, -5.05f)),
            ("d_puerta_salon", new(-25.5f, 1.5f, 7.5f), new(-25.93f, 1.1f, 6.0f)),
            ("d_puerta_clave", new(-29.4f, 1.6f, 20.2f), new(-27.6f, 1.1f, 21.6f)),
            ("d_puerta_biblioteca", new(-20f, 1.5f, -4.0f), new(-20f, 1.05f, -2.0f)),
            ("d_puerta_bano", new(-22.0f, 1.5f, -3.3f), new(-23.6f, 1.05f, -3.3f)),
            ("d_timbre", new(12.9f, 1.5f, 11.3f), new(13.9f, 1.2f, 11.1f)),
            ("d_campana", new(4.0f, 1.62f, 4.6f), new(4.0f, 2.1f, 2.6f)),
            ("d_pedazos", new(15.4f, 0.75f, 22.95f), new(15.5f, 0.03f, 22.2f)),
            ("d_mochilas", new(-22.9f, 1.45f, 12.0f), new(-21.1f, 1.0f, 12.2f)),
            ("d_mural", new(-22.7f, 1.6f, 9.6f), new(-21.1f, 1.55f, 9.6f)),
            ("d_juguetero", new(-22.6f, 1.2f, 9.3f), new(-21.2f, .45f, 9.6f)),
            ("d_dispensador", new(-25.0f, 1.45f, 12.7f), new(-26.7f, .8f, 13.3f)),
            ("d_sueter", new(-25.3f, 1.35f, 13.1f), new(-26.6f, .65f, 12.4f)),
            ("d_dvd", new(-25.4f, 1.6f, 12.5f), new(-26.9f, 1.5f, 12.45f)),
            ("d_apagador", new(-25.0f, 1.5f, 7.0f), new(-25.16f, 1.25f, 6.1f)),
            ("d_direccion_2", new(13.3f, 1.62f, 11.3f), new(9.6f, .8f, 7.2f)),
            ("d_direccion_3", new(9.8f, 1.62f, 9.6f), new(13.6f, 1.1f, 8.2f)),
            ("d_tinaco_afuera", new(8.0f, 2.6f, 17.5f), new(16.8f, 3.6f, 21.2f)),
            ("d_seto_afuera", new(-3.4f, 1.3f, 11.0f), new(-1.75f, .3f, 9.5f)),
            ("d_arbol_afuera", new(-3.2f, 1.62f, 15.5f), new(-6f, 2.6f, 20f)),
            ("d_castillo_afuera", new(-12.2f, 1.62f, 16.2f), new(-13.4f, 1.3f, 14.1f)),
            ("d_reciclaje_afuera", new(-7.0f, 1.5f, 4.3f), new(-7.4f, .5f, 2.05f)),
            ("d_calle_afuera", new(8f, 1.62f, 33.5f), new(-6f, 1.2f, 28.5f)),
            ("d_closet", new(21.0f, 1.62f, -12.4f), new(21.35f, 1.0f, -10.3f)),
            ("d_toallero", new(14.2f, 1.5f, -11.6f), new(14.2f, 1.1f, -10.1f)),
            ("d_vestidor", new(12.0f, 1.62f, -14.6f), new(9.2f, .9f, -15.4f)),
            ("d_escalerilla", new(17.6f, 1.62f, -14.6f), new(14.2f, -.4f, -17.2f)),
            ("d_cafe_vitrina", new(24.0f, 1.55f, 10.2f), new(25.1f, 1.05f, 10.2f)),
            ("d_cafe_comida", new(24.55f, 1.35f, 9.9f), new(25.05f, 1.0f, 9.9f)),
            ("d_cafe_bebida", new(24.55f, 1.35f, 10.75f), new(25.05f, 1.0f, 10.75f)),
            ("d_cafe_caja", new(24.0f, 1.55f, 12.3f), new(25.05f, 1.05f, 11.95f)),
            ("d_cafe_menu", new(23.2f, 1.62f, 10.5f), new(26.8f, 1.95f, 10.5f)),
            ("d_cafe_casilleros", new(23.0f, 1.6f, 13.4f), new(21.3f, 1.1f, 12.7f)),
            ("d_cafe_olvidada", new(22.05f, 1.45f, 13.0f), new(21.3f, 1.2f, 13.04f)),
            ("d_cafe_mesas", new(21.5f, 1.62f, 13.7f), new(25.5f, .7f, 15.4f)),
            ("d_cafe_cocina", new(26.0f, 1.62f, 8.7f), new(26.3f, 1.0f, 11.6f)),
            ("d_cafe_entrada", new(26.2f, 1.62f, 16.4f), new(21.4f, 1.1f, 11.2f)),
            ("d_cafe_techo_afuera", new(17.0f, 6.5f, 21.5f), new(24f, 2.6f, 13f)),
            ("d_gas_afuera", new(24.2f, 1.6f, 18.9f), new(26.0f, .9f, 17.2f)),
            ("d_juana", new(24.45f, 1.50f, 12.15f), new(25.75f, 1.12f, 12.04f)),
            ("d_juana_cara", new(25.12f, 1.48f, 12.16f), new(25.75f, 1.43f, 12.04f)),
            ("d_monitoreo", new(12.1f, 1.62f, 9.55f), new(13.9f, 1.7f, 9.58f)),
            ("d_oficina_sur", new(11.4f, 1.62f, 9.3f), new(11.1f, .6f, 11.8f)),
            ("d_maq_tablero", new(28.10f, 1.60f, -21.75f), new(29.70f, 1.42f, -21.75f)),
            ("d_maq_agua", new(29.30f, 1.60f, -22.4f), new(27.40f, 1.35f, -23.6f)),
            ("d_maq_bomba", new(28.75f, 1.55f, -23.9f), new(27.70f, .45f, -25.0f)),
            ("d_maq_caldera", new(28.30f, 1.60f, -24.9f), new(28.95f, 1.0f, -26.6f)),
            ("d_maq_banco", new(28.25f, 1.60f, -24.7f), new(29.55f, .95f, -25.4f)),
            ("d_maq_filtro", new(28.95f, 1.60f, -20.6f), new(27.75f, .75f, -21.5f)),
            ("d_maq_salida", new(28.40f, 1.62f, -25.6f), new(28.6f, 1.3f, -20.0f)),
            ("d_maq_techo_afuera", new(22.5f, 7.5f, -4.0f), new(28.5f, 2f, -23f)),
            ("d_camara_afuera", new(18.9f, 1.9f, 4.6f), new(20.6f, 2.6f, 5.7f)),
            ("d_casillero_1", new(22.15f, 1.5f, 11.95f), new(21.3f, 1.05f, 11.72f)),
            ("d_gabinetes", new(12.4f, 1.45f, 8.0f), new(12.4f, .42f, 6.3f)),
            ("d_maq_instrumentos", new(28.93f, 1.42f, -25.25f), new(28.93f, 1.27f, -26.3f)),
            ("d_maq_switch", new(28.95f, 1.55f, -21.2f), new(29.70f, 1.40f, -21.05f)),
            ("d_maq_valvula", new(28.6f, 1.55f, -21.2f), new(27.75f, 1.05f, -21.45f)),
            ("d_salon_4", new(-3.6f, 1.6f, 7.0f), new(-8.6f, .8f, 11.0f)),
            ("d_salon_4_afuera", new(-1.0f, 1.62f, 19.5f), new(-5.5f, 1.4f, 10f)),
            ("d_salon_4_puerta_afuera", new(-4.6f, 1.62f, 3.0f), new(-8.0f, 1.4f, 6f)),
            ("d_teofila", new(0.9f, 1.5f, 43.2f), new(1.25f, 1.25f, 44.8f)),
            ("d_teofila_cara", new(1.15f, 1.40f, 44.1f), new(1.25f, 1.34f, 44.77f)),
            ("d_tienda_mostrador", new(0.2f, 1.55f, 43.1f), new(.6f, 1.02f, 43.9f)),
            ("d_tienda_estante", new(-2.9f, 1.5f, 45.6f), new(-3.0f, 1.2f, 47.4f)),
            ("d_tienda_refri", new(-2.2f, 1.5f, 43.4f), new(-4.1f, 1.0f, 44.6f)),
            ("d_barda_afuera", new(32.6f, 1.6f, 11.6f), new(30.1f, 1.4f, 9.1f)),
            ("d_capilla_afuera", new(-33.4f, 1.6f, -4.0f), new(-41f, 3.8f, -9.5f)),
            ("d_embrujada_afuera", new(-33.4f, 1.6f, 13.5f), new(-41f, 2.8f, 9f)),
            ("d_reja_afuera", new(0f, 1.62f, 26.0f), new(0f, 1.6f, 40f)),
            ("d_casona_atras_afuera", new(-9.4f, 1.62f, 50.0f), new(-12.4f, 1.0f, 46.5f)),
            ("q_esquina_salon", new(-23.5f, 1.5f, 9.8f), new(-26.9f, 1.0f, 13.9f)),
            ("q_esquina_salon_2", new(-23.5f, 1.5f, 10.5f), new(-21.1f, 1.0f, 6.1f)),
            ("q_esquina_salon_afuera", new(-0.8f, 1.6f, 3.2f), new(-3.0f, 1.0f, 6.0f)),
            ("q_esquina_salon_atras_afuera", new(-0.6f, 1.6f, 16.6f), new(-3.0f, 1.0f, 14.0f)),
            ("q_lampara_verde_afuera", new(22.6f, 1.6f, 3.4f), new(24.6f, 2.8f, 5.7f)),
            ("q_vestidores_let", new(14.9f, 1.62f, -13.0f), new(12.5f, 2.3f, -13.4f)),
            ("q_caja_juana", new(23.9f, 1.55f, 12.4f), new(25.0f, 1.1f, 12.0f)),
            ("q_audiovisual", new(17.6f, 1.55f, 9.8f), new(14.2f, 1.2f, 9.8f)),
            ("q_audiovisual_2", new(14.6f, 1.6f, 11.4f), new(20.5f, 1.1f, 8.0f)),
            ("q_pc_directora", new(11.98f, 1.42f, 10.86f), new(11.82f, 0.92f, 10.15f)),
            ("q_pc_atras", new(11.2f, 1.5f, 9.0f), new(11.8f, 0.95f, 10.05f)),
            ("q_palomitera", new(19.1f, 1.45f, 7.5f), new(20.4f, 0.95f, 6.75f)),
            ("q_carteles", new(16.9f, 1.55f, 9.4f), new(17.0f, 1.5f, 11.9f)),
            ("q_registradora_juana", new(25.75f, 1.55f, 12.05f), new(24.9f, 1.05f, 12.02f)),
            ("q_botanas", new(2.9f, 1.55f, 42.4f), new(4.3f, 1.45f, 42.95f)),
            ("q_anaquel", new(2.2f, 1.5f, 45.9f), new(2.0f, 1.15f, 47.4f)),
            ("q_dulces", new(0.35f, 1.42f, 43.25f), new(0.35f, 1.0f, 43.85f)),
            ("q_gato", new(1.75f, 1.42f, 43.25f), new(2.1f, 1.03f, 44.0f)),
            ("q_caja_teofila", new(3.35f, 1.5f, 44.85f), new(3.75f, 1.15f, 43.95f)),
            ("q_clientes", new(-3.0f, 1.5f, 45.9f), new(-3.0f, 1.0f, 47.4f)),
            ("q_barda_afuera", new(31.5f, 1.65f, 9.9f), new(30.1f, 1.55f, 9.2f)),
            ("q_placa_vestidor", new(13.5f, 1.62f, -15.6f), new(12.5f, 1.62f, -15.9f)),
            ("w_fachada_afuera", new(0f, 1.7f, 36.5f), new(-3.2f, 1.5f, 28.1f)),
            ("w_bienvenidos_afuera", new(0f, 1.7f, 23.5f), new(0f, 2.9f, 28f)),
            ("y_bib_entrada", new(-20.2f, 1.62f, -2.7f), new(-20.6f, 1.0f, -9f)),
            ("y_bib_ivette", new(-22.6f, 1.62f, -3.6f), new(-16.5f, .9f, -6.2f)),
            ("y_bib_rincon", new(-25.2f, 1.6f, -6.4f), new(-23.3f, .4f, -8.2f)),
            ("y_bib_lomos", new(-20.9f, 1.6f, -14.3f), new(-20.6f, 1.35f, -15.8f)),
            ("y_bib_torniquete", new(-21.3f, 1.55f, -4.2f), new(-21.5f, .75f, -5.8f)),
            ("y_bib_puertita", new(-16.4f, 1.62f, -3.2f), new(-14.6f, .7f, -5.0f)),
            ("y_int_fondo", new(22.3f, 1.62f, 6.7f), new(25.4f, .8f, 7.5f)),
            ("y_int_lavadero", new(24.8f, 1.55f, 6.6f), new(23.6f, .7f, 8.3f)),
            ("y_int_escobas", new(24.6f, 1.62f, 7.9f), new(24.1f, .9f, 6.0f)),
            ("y_int_rincon", new(24.2f, 1.62f, 6.9f), new(21.6f, .8f, 7.9f)),
            ("y_botes_afuera", new(-7.1f, 1.35f, 3.3f), new(-7.4f, .55f, 2.05f)),
            ("z_nave", new(25.4f, 1.62f, -21.6f), new(2f, .4f, -32f)),
            ("z_barda", new(4.2f, 1.62f, -22.2f), new(-3.4f, 1.0f, -28.5f)),
            ("z_puerta", new(.9f, 1.62f, -21.9f), new(-1.5f, 1.4f, -22.4f)),
            ("z_pozo", new(-8.9f, 1.62f, -25.6f), new(-4.6f, -1.4f, -29.8f)),
            ("z_fondo", new(-6.6f, -13.2f, -30.6f), new(-3.6f, -15.0f, -28.6f)),
            ("z_subir", new(-3.6f, -13f, -29.0f), new(-5.2f, -3f, -29.8f)),
            ("z_entrada", new(18f, 1.62f, -10.9f), new(14f, 1.2f, -24f)),
            ("z_caja", new(24.0f, 1.6f, -34.6f), new(26.9f, 1.2f, -37.9f)),
            ("z_llenar", new(28.6f, 1.6f, -20.2f), new(27.35f, 1.35f, -20.3f)),
            ("z_nave_afuera", new(-6f, 1.62f, -14f), new(-2f, 2.6f, -21f)),
            ("z_techo_afuera", new(-20f, 14f, 6f), new(8f, 2f, -28f)),
            ("t_frente_afuera", new(-0.3f, 1.65f, 34.6f), new(-0.3f, 1.75f, 40.6f)),
            ("t_fruta_afuera", new(-0.3f, 1.62f, 38.0f), new(-0.1f, .75f, 40.2f)),
            ("t_puerta_afuera", new(-3.0f, 1.62f, 37.9f), new(-3.1f, 1.45f, 40.5f)),
            ("t_banca_afuera", new(2.6f, 1.5f, 38.3f), new(3.0f, 1.05f, 40.4f)),
            ("t_atras_afuera", new(1.6f, 1.62f, 50.1f), new(-.4f, 1.3f, 47.7f)),
            ("t_servicio_afuera", new(1.0f, 1.62f, 50.0f), new(3.2f, .9f, 47.8f)),
            ("t_callejon_afuera", new(9.0f, 1.62f, 49.6f), new(-2f, 1.2f, 48.6f)),
            ("w_tienda_afuera", new(-0.5f, 1.7f, 35.5f), new(-0.5f, 2.3f, 40.6f)),
            ("w_tortilleria_afuera", new(-36.5f, 1.7f, 35f), new(-37.6f, 2.7f, 40.6f)),
            ("w_polleria_afuera", new(15.2f, 1.7f, 35.6f), new(15.2f, 2.7f, 40.6f)),
            ("w_papeleria_afuera", new(-6.5f, 1.7f, 36f), new(-6.5f, 2.6f, 40.6f)),
            ("w_salones_afuera", new(-9f, 1.7f, 2.6f), new(-9.5f, 2.2f, 6f)),
            ("w_direccion_afuera", new(10.4f, 1.7f, 3.2f), new(10.4f, 2.2f, 6f)),
            ("w_bib_afuera", new(-20f, 1.7f, 1.2f), new(-20f, 2.2f, -2f)),
            ("w_banos_afuera", new(14f, 1.7f, 29.4f), new(14f, 2.1f, 25f)),
            ("w_callejon_afuera", new(-6f, 1.6f, 49.4f), new(-12f, 1.6f, 50.4f)),
            ("w_casona_afuera", new(-13.5f, 1.6f, 45.5f), new(-18.4f, 1.6f, 43.7f)),
            ("x_caf_no", new(24f, 1.6f, 11.5f), new(21.2f, 1.3f, 8.6f)),
            ("x_caf_ne", new(24f, 1.6f, 11.5f), new(26.9f, 1.3f, 8.6f)),
            ("x_caf_so", new(24f, 1.6f, 13.5f), new(21.2f, 1.3f, 16.9f)),
            ("x_caf_se", new(24f, 1.6f, 13.5f), new(26.9f, 1.3f, 16.9f)),
            ("x_caf_ext_so_afuera", new(18.6f, 1.6f, 19.5f), new(20.9f, 1.3f, 17.1f)),
            ("x_caf_ext_se_afuera", new(29.2f, 1.6f, 19.5f), new(27.1f, 1.3f, 17.1f)),
            ("w_corcho", new(-22.6f, 1.6f, 9.6f), new(-21.1f, 1.9f, 9.6f)),
            ("w_menu", new(23.6f, 1.6f, 11.8f), new(26.9f, 1.9f, 11.6f)),
            ("w_reglas", new(24.6f, 1.6f, -19.4f), new(26.9f, 1.8f, -19.4f)),
            ("q_casillero_tenis", new(21.75f, 0.50f, 12.66f), new(21.24f, 0.10f, 12.60f)),
            ("q_espejo_bano", new(17.6f, 1.55f, 22.4f), new(19.3f, 1.3f, 22.55f)),
            ("q_callejon_afuera", new(31.6f, 1.6f, 11.5f), new(31.6f, 1.4f, 6.0f)),
            ("q_caja_fuerte", new(10.75f, 0.95f, 10.8f), new(10.75f, 0.35f, 11.7f)),
            ("q_gas_afuera", new(25.0f, 1.25f, 18.6f), new(26.0f, 0.6f, 17.4f)),
            ("q_teclado_afuera", new(-28.5f, 1.45f, 21.98f), new(-27.7f, 1.3f, 21.98f)),
            ("q_regadera", new(11.3f, 1.5f, -18.3f), new(9.6f, 0.2f, -19.4f)),
            ("q_coladera_bano", new(16.9f, 1.3f, 23.2f), new(16.4f, 0.0f, 22.2f)),
            ("q_bolsas_afuera", new(24.2f, 1.2f, 3.6f), new(25.4f, 0.1f, 2.6f)),
            ("q_casillero_1", new(22.0f, 1.5f, 11.70f), new(21.25f, 1.28f, 11.74f)),
            ("q_casillero_2", new(22.0f, 1.4f, 12.1f), new(21.25f, 1.15f, 12.16f)),
            ("q_casillero_3", new(22.25f, 1.45f, 12.62f), new(21.25f, 0.85f, 12.60f)),
            ("q_bano_biblioteca", new(-23.95f, 1.5f, -2.6f), new(-25.9f, 1.0f, -3.4f)),
            ("q_puerta_vestidor", new(13.6f, 1.5f, -15.0f), new(12.45f, 0.9f, -15.2f)),
            ("q_manija", new(-26.05f, 1.35f, 5.2f), new(-25.6f, 1.0f, 6.0f)),
            ("d_estantes", new(-21.4f, 1.62f, -9.2f), new(-19.4f, 1.3f, -13.5f)),
        };

        public static void Previa()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-nbpVistas");
            var filtro = i >= 0 && i + 1 < args.Length ? args[i + 1].Split(',').Where(x => x.Length > 0 && x[0] != '-').ToArray() : new string[0];
            Directory.CreateDirectory(Salida);

            EditorSceneManager.OpenScene(NbpKinder.Principal, OpenSceneMode.Single);
            foreach (var s in EditorBuildSettings.scenes.Skip(1)) EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive);
            var ciclo = Object.FindAnyObjectByType<CicloDiaNoche>();
            var prueba = Object.FindAnyObjectByType<PruebaAutomatica>();
            var cam = ciclo.camara;
            cam.transform.SetParent(null);
            var mano = cam.GetComponentInChildren<ManoMaestra>(true);
            mano.gameObject.SetActive(false);
            var rt = new RenderTexture(1200, 540, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            RenderSettings.ambientMode = AmbientMode.Trilight;
            var tomas = prueba.vistas.Select((v, k) => (n: v.name.Substring("vista_".Length), ojo: v.position + Vector3.up * 1.62f, mira: prueba.mirar[k].position))
                .Concat(Detalles.Select(d => (n: d.nombre, ojo: Unity(d.ojo), mira: Unity(d.mira))));
            foreach (var (n, ojo, mira) in tomas.Concat(TomasActuadas(mano)))
            {
                if (filtro.Length > 0 && !filtro.Any(n.Contains)) { continue; }
                float h = n.Contains("noche") ? 21f : 10f, luz = Sol.Luz(h);
                bool dentro = !new[] { "entrada", "patio", "juegos", "pasillo", "noche", "explanada", "jardin", "afuera", "sentencias", "clave", "Teclear", "AbrirPuerta", "cafeteria_afuera", "maquinas_afuera" }.Any(n.Contains);
                ciclo.sol.transform.rotation = luz > 0.1f ? Quaternion.Euler(Sol.Elevacion(h), Sol.Azimut(h), 0) : Quaternion.Euler(55, 35, 0);
                ciclo.sol.intensity = luz > 0.1f ? 1.25f : 0.22f;
                CicloDiaNoche.Ambiente(luz, 0f, dentro ? 1f : 0f);
                foreach (var q in Object.FindObjectsByType<Personaje>()) foreach (var d in q.GetComponentsInChildren<Renderer>()) d.enabled = !n.StartsWith("q_") || n == "q_caja_juana";
                cam.transform.position = ojo;
                cam.transform.LookAt(mira);
                Actuar(n, mano);
                var pedido = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                RenderPipeline.SubmitRenderRequest(cam, pedido);
                RenderPipeline.SubmitRenderRequest(cam, pedido);
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                File.WriteAllBytes($"{Salida}/{n}.jpg", tex.EncodeToJPG(88));
                Debug.Log($"[NBP] previa {n}");
            }
        }

        /// Tomas con alguien en pose: la cara de asco, agachada, y un momento de cada gesto de la mano.
        static (string n, Vector3 ojo, Vector3 mira)[] TomasActuadas(ManoMaestra mano)
        {
            Object.FindAnyObjectByType<Intendenta>().transform.position = new Vector3(24.6f, 0.03f, -22.5f);   // en el baño, para verla bien
            Vector3 iv = Object.FindAnyObjectByType<Ivette>().transform.position, inte = Object.FindAnyObjectByType<Intendenta>().transform.position;
            var ropa = Object.FindObjectsByType<CuerpoMaestra>().First(c => !c.traje).transform;
            var conTraje = Object.FindObjectsByType<CuerpoMaestra>().First(c => c.traje).transform;
            ropa.SetPositionAndRotation(Unity(new(17.5f, 0.03f, -12.6f)), Quaternion.Euler(0, 180f, 0));
            conTraje.SetPositionAndRotation(Unity(new(16.6f, 0.03f, -12.6f)), Quaternion.Euler(0, 180f, 0));
            return new[]
            {
                ("a_maestra", Unity(new(17.05f, 1.2f, -14.9f)), Unity(new(17.05f, 0.88f, -12.6f))),
                ("a_asco_ivette", iv + new Vector3(0.35f, 1.5f, -1.15f), iv + Vector3.up * 1.42f),
                ("a_asco_intendenta", inte + new Vector3(0.3f, 1.42f, -1.1f), inte + Vector3.up * 1.32f),
                ("a_limpiar_intendenta", inte + new Vector3(1.6f, 1.3f, -0.9f), inte + Vector3.up * 0.75f),
                ("m_JalarPalanca", Unity(new(13.90f, 1.45f, 20.45f)), Unity(new(13.79f, 0.6f, 19.60f))),
                ("m_Desenrollar", Unity(new(13.83f, 1.25f, 20.50f)), Unity(new(14.30f, 0.6f, 20.15f))),
                ("m_Cortar", Unity(new(13.83f, 1.25f, 20.50f)), Unity(new(14.30f, 0.6f, 20.15f))),
                ("m_Teclear", Unity(new(-28.4f, 1.5f, 21.9f)), Unity(new(-27.74f, 1.3f, 21.98f))),
                // la puerta en cuatro momentos: llega, agarra, baja la palanca y suelta; y con el saco de Miranda
                ("m_AbrirPuerta_16", Unity(new(-2.75f, 1.62f, 39.9f)), Unity(new(-2.45f, 1.12f, 40.6f))),
                ("m_AbrirPuerta_25", Unity(new(-2.75f, 1.62f, 39.9f)), Unity(new(-2.45f, 1.12f, 40.6f))),
                ("m_AbrirPuerta_40", Unity(new(-2.75f, 1.62f, 39.9f)), Unity(new(-2.45f, 1.12f, 40.6f))),
                ("m_AbrirPuerta_60", Unity(new(-2.75f, 1.62f, 39.9f)), Unity(new(-2.45f, 1.12f, 40.6f))),
                ("m_AbrirPuerta_40_saco", Unity(new(-2.75f, 1.62f, 39.9f)), Unity(new(-2.45f, 1.12f, 40.6f))),
                ("m_Presionar_50_saco", Unity(new(13.25f, 1.5f, 11.0f)), Unity(new(13.88f, 1.13f, 11.1f))),
                ("m_Presionar", Unity(new(13.25f, 1.5f, 11.0f)), Unity(new(13.88f, 1.13f, 11.1f))),
                ("m_Lanzar", Unity(new(15.00f, 1.62f, 23.40f)), Unity(new(15.40f, 1.2f, 20.80f))),
            };
        }

        static GameObject utileria;

        static void Actuar(string n, ManoMaestra mano)
        {
            if (utileria != null) Object.DestroyImmediate(utileria);
            mano.gameObject.SetActive(n.StartsWith("m_"));
            Camera.main.cullingMask = n == "a_maestra" ? ~0 : ~(1 << Capas.SoloEspejo);
            if (n == "a_maestra") foreach (var c in Object.FindObjectsByType<CuerpoMaestra>()) c.Posar(0f);
            if (n.StartsWith("d_juana")) Object.FindAnyObjectByType<Juana>().Posar(0f);
            if (n.StartsWith("q_casillero") || n is "d_casillero_1" or "d_gabinetes" or "d_cafe_casilleros") foreach (var p in Object.FindObjectsByType<PuertaMueble>()) if (n != "d_cafe_casilleros" ? !p.conCandado : p.empiezaAbierta) p.transform.localRotation = Quaternion.Euler(0, p.anguloAbierta, 0);
            if (n == "a_asco_ivette") Object.FindAnyObjectByType<Ivette>().Posar(1f);
            if (n == "a_asco_intendenta") Object.FindAnyObjectByType<Intendenta>().Posar(1f);
            if (n == "a_limpiar_intendenta") Object.FindAnyObjectByType<Intendenta>().Posar(0.4f, 1f);
            var partes = n.Split('_');                       // m_<gesto>[_<momento de 0 a 100>][_saco]
            if (partes[0] == "m" && System.Enum.TryParse<Gesto>(partes[1], out var g))
            {
                var ojos = mano.transform;
                var donde = ojos.position + ojos.forward * 0.6f;
                if (g == Gesto.AbrirPuerta)
                {
                    var p = Object.FindObjectsByType<Puerta>().OrderBy(q => (q.transform.position - ojos.position).sqrMagnitude).First().transform;
                    donde = p.TransformPoint(Puerta.PuntoManija(p.GetComponent<MeshFilter>().sharedMesh.bounds, p.InverseTransformPoint(ojos.position)));
                }
                mano.PonerSaco(n.EndsWith("_saco"));
                mano.Posar(g, partes.Length > 2 && int.TryParse(partes[2], out var u) ? u / 100f : g == Gesto.Lanzar ? 0.6f : 0.5f, donde);
            }
            // el papel solo existe jugando: aquí se dibuja una tira regada y unos pedazos en cada estado
            if (n is not ("m_Desenrollar" or "04_banos_ninas" or "d_bano_biblioteca" or "d_papel" or "d_pedazos")) return;
            utileria = new GameObject("utileria");
            var mats = NbpKinder.MaterialesDePapel();
            foreach (var r in Object.FindObjectsByType<RolloPapel>())
            {
                float largo = r.name == "papel_ninas_0" ? 6f : r.name == "papel_biblioteca_0" ? 3.2f : 0.14f;
                Papel(CintaPapel.Tira(largo, r.afuera * 0.055f, 0.032f - r.transform.position.y, Vector3.forward, r.afuera, r.direccion, r.alcance), r.transform.position, mats.limpio);
            }
            foreach (var (e, px) in new[] { (EstadoPapel.Popo, 15.1f), (EstadoPapel.Popo, 15.7f), (EstadoPapel.Pipi, 16.3f) })
                Necesidad.Crear(e, mats, Unity(new(px, 0.031f, 22.2f))).transform.SetParent(utileria.transform);
            float x = 14.8f;
            foreach (var (m, l) in new[] { (mats.limpio, 0.6f), (mats.limpio, 2.4f), (mats.mojado, 1.2f), (mats.pipi, 1.2f), (mats.popo, 1.2f) })
                Papel(CintaPapel.Monton(l, (int)(x * 10)), Unity(new(x += 0.42f, 0.031f, 21.45f)), m);
        }

        static void Papel(System.Collections.Generic.List<CintaPapel.Punto> puntos, Vector3 donde, Material m)
        {
            var go = new GameObject("papel", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(utileria.transform);
            go.transform.position = donde;
            var malla = new Mesh();
            CintaPapel.Malla(malla, puntos);
            go.GetComponent<MeshFilter>().sharedMesh = malla;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// De coordenadas de kinder.py a Unity (el sur de Blender es -z en Unity).
        static Vector3 Unity(Vector3 p) => new(p.x, p.y, -p.z);

        /// Todas cruzan la explanada, cada quien a su paso: cuadros para un video. game/unity/nbp.sh desfile
        public static void Desfile()
        {
            string carpeta = Salida + "/desfile";
            if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true);
            Directory.CreateDirectory(carpeta);
            EditorSceneManager.OpenScene(NbpKinder.Principal, OpenSceneMode.Single);
            var ciclo = Object.FindAnyObjectByType<CicloDiaNoche>();
            var cam = ciclo.camara;
            cam.transform.SetParent(null);
            cam.GetComponentInChildren<ManoMaestra>(true).gameObject.SetActive(false);
            cam.cullingMask = ~(1 << Capas.SoloEspejo);
            cam.fieldOfView = 56f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            ciclo.sol.transform.rotation = Quaternion.Euler(Sol.Elevacion(10f), Sol.Azimut(10f), 0);
            CicloDiaNoche.Ambiente(Sol.Luz(10f), 0f, 0f);
            var rt = new RenderTexture(1200, 540, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            var quienes = Object.FindObjectsByType<Companera>().OrderBy(c => c.grupo).Select(c => (Personaje)c).ToList();
            quienes.Add(Object.FindAnyObjectByType<Directora>());
            quienes.Add(Object.FindAnyObjectByType<Intendenta>());
            var ninos = Object.FindObjectsByType<Nino>().OrderBy(x => x.numero).Take(3).ToArray();
            quienes.AddRange(ninos);
            var centro = Unity(new(15f, 0.02f, -3.4f));
            var copias = quienes.Select(p =>
            {
                var c = Object.Instantiate(p.gameObject);
                c.SetActive(true);
                foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                return c.GetComponent<Personaje>();
            }).ToArray();
            var x = quienes.Select((p, i) => -5.2f + (i * 7 % 9) * 0.62f).ToArray();
            var fase = new float[copias.Length];
            const float dt = 1f / 30f;
            for (int k = -6; k < 190; k++)          // los primeros solo calientan los materiales
            {
                for (int i = 0; i < copias.Length; i++)
                {
                    float v = quienes[i] is Nino ? (i % 2 == 0 ? 2.3f : 1.1f) : 1.25f * copias[i].Prisa;
                    x[i] += v * dt;
                    if (x[i] > 5.4f) x[i] = -5.4f;
                    copias[i].transform.SetPositionAndRotation(centro + new Vector3(x[i], 0, 2.4f - i * 0.45f), Quaternion.Euler(0, -90f, 0));
                    fase[i] += dt * Mathf.PI * 2f * v / copias[i].PosarPaso(v, fase[i]);
                }
                cam.transform.position = centro + new Vector3(0, 1.30f, -4.5f);
                cam.transform.LookAt(centro + Vector3.up * 0.75f);
                RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                if (k >= 0) File.WriteAllBytes($"{carpeta}/{k:000}.jpg", tex.EncodeToJPG(90));
                Object.DestroyImmediate(tex);
            }
            Debug.Log("[NBP] desfile listo");
        }

        /// Una hoja por persona, para revisar la caminata sin compilar: seis momentos del paso vistos de lado y sus ademanes de frente.
        /// game/unity/nbp.sh pasos
        public static void Pasos()
        {
            Directory.CreateDirectory(Salida);
            EditorSceneManager.OpenScene(NbpKinder.Principal, OpenSceneMode.Single);
            foreach (var s in EditorBuildSettings.scenes.Skip(1)) EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive);
            var ciclo = Object.FindAnyObjectByType<CicloDiaNoche>();
            var cam = ciclo.camara;
            cam.transform.SetParent(null);
            cam.GetComponentInChildren<ManoMaestra>(true).gameObject.SetActive(false);
            cam.cullingMask = ~(1 << Capas.SoloEspejo);
            cam.fieldOfView = 46f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            ciclo.sol.transform.rotation = Quaternion.Euler(Sol.Elevacion(10f), Sol.Azimut(10f), 0);
            CicloDiaNoche.Ambiente(Sol.Luz(10f), 0f, 0f);
            var rt = new RenderTexture(1500, 460, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            var personas = new System.Collections.Generic.List<(string n, Personaje p, float v)> { ("directora", Object.FindAnyObjectByType<Directora>(), 1.1f), ("intendenta", Object.FindAnyObjectByType<Intendenta>(), 1.25f), ("ivette", Object.FindAnyObjectByType<Ivette>(), 1.2f), ("teofila", Object.FindAnyObjectByType<Teofila>(), 0.6f) };
            personas.AddRange(Object.FindObjectsByType<Companera>().OrderBy(c => c.grupo).Select(c => (Cuenta.Ids[c.grupo - 1], (Personaje)c, 1.3f)));
            var nino = Object.FindObjectsByType<Nino>().OrderBy(x => x.numero).First();
            personas.Add(("nino", nino, 1.1f));
            personas.Add(("nino_corre", nino, 2.4f));
            var centro = Unity(new(15f, 0.02f, -3.4f));
            foreach (var (n, p, v) in personas)
            {
                var copias = new System.Collections.Generic.List<GameObject>();
                for (int i = 0; i < 10; i++)
                {
                    bool gesto = i >= 6;
                    var c = Object.Instantiate(p.gameObject);
                    foreach (var r in c.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                    c.SetActive(true);
                    c.transform.SetPositionAndRotation(centro + Vector3.right * ((i - 4.5f) * 1.02f), Quaternion.Euler(0, gesto || i < 2 ? 0f : 90f, 0));
                    c.GetComponent<Personaje>().PosarPaso(gesto ? 0f : v, i * Mathf.PI / 3f, gesto ? new[] { Ademan.Ninguno, Ademan.Hablar, Ademan.Reloj, Ademan.Pelo }[i - 6] : Ademan.Ninguno);
                    copias.Add(c);
                }
                bool chico = n.StartsWith("nino");
                cam.transform.position = centro + new Vector3(0, chico ? 0.8f : 1.1f, -4.3f);
                cam.transform.LookAt(centro + Vector3.up * (chico ? 0.55f : 0.82f));
                var pedido = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                RenderPipeline.SubmitRenderRequest(cam, pedido);
                RenderPipeline.SubmitRenderRequest(cam, pedido);
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                File.WriteAllBytes($"{Salida}/paso_{n}.jpg", tex.EncodeToJPG(88));
                foreach (var c in copias) Object.DestroyImmediate(c);
                Debug.Log($"[NBP] pasos {n}");
            }
        }

        /// Abre cada puerta poco a poco y reporta contra qué mueble o muro choca: game/unity/nbp.sh puertas
        public static void Puertas()
        {
            EditorSceneManager.OpenScene(NbpKinder.Principal, OpenSceneMode.Single);
            foreach (var s in EditorBuildSettings.scenes.Skip(1)) EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive);
            int malas = 0;
            var puertas = Object.FindObjectsByType<Puerta>().OrderBy(p => p.name).ToArray();
            foreach (var p in puertas)
            {
                var inicial = p.transform.localRotation;
                var malla = p.GetComponent<MeshFilter>().sharedMesh.bounds;
                bool enX = malla.size.x > malla.size.z;
                // solo la hoja: sin los 12 cm junto a la bisagra (ahí siempre toca su marco) ni el filo de abajo
                var medio = malla.extents;
                var centro = malla.center;
                if (enX) { medio.x -= 0.06f; centro.x += Mathf.Sign(malla.center.x) * 0.06f; medio.z = 0.012f; centro.z = 0; }
                else { medio.z -= 0.06f; centro.z += Mathf.Sign(malla.center.z) * 0.06f; medio.x = 0.012f; centro.x = 0; }
                medio.y -= 0.05f;
                string choque = null;
                for (float a = 10f; a <= Mathf.Abs(p.anguloAbierta) && choque == null; a += 5f)
                {
                    p.transform.localRotation = inicial * Quaternion.Euler(0, Mathf.Sign(p.anguloAbierta) * a, 0);
                    Physics.SyncTransforms();
                    foreach (var c in Physics.OverlapBox(p.transform.TransformPoint(centro), medio, p.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                        if (!c.transform.IsChildOf(p.transform) && c.GetComponentInParent<Puerta>() == null && c.GetComponentInParent<Personaje>() == null) { choque = $"{c.name} a los {a:F0}°"; break; }
                }
                p.transform.localRotation = inicial;
                Physics.SyncTransforms();
                if (choque != null) malas++;
                Debug.Log($"[NBP] puerta {p.name}: {(choque == null ? "abre libre" : "CHOCA con " + choque)}");
            }
            Debug.Log($"[NBP] puertas: {puertas.Length - malas} de {puertas.Length} abren sin chocar");
        }

        /// Busca rendijas: desde varios puntos de cada cuarto lanza rayos a todos lados. Si el primero que tocan no es algo del propio edificio, una puerta,
        /// su marco o un vidrio, por ahí se ve para afuera. game/unity/nbp.sh rendijas [cuarto,cuarto]
        public static void Rendijas()
        {
            var args = System.Environment.GetCommandLineArgs();
            int k = System.Array.IndexOf(args, "-nbpCuartos");
            var solo = k >= 0 && k + 1 < args.Length ? args[k + 1].Split(',').Where(x => x.Length > 0 && x[0] != '-').ToArray() : new string[0];
            EditorSceneManager.OpenScene(NbpKinder.Principal, OpenSceneMode.Single);
            foreach (var e in EditorBuildSettings.scenes.Skip(1)) EditorSceneManager.OpenScene(e.path, OpenSceneMode.Additive);
            Physics.SyncTransforms();
            const int Rayos = 7000;
            var gestor = Object.FindAnyObjectByType<GestorZonas>();
            var salas = gestor.salas.Where(x => !string.IsNullOrEmpty(x.zona) && (solo.Length == 0 || solo.Contains(x.id))).ToArray();
            var permitidas = new System.Text.RegularExpressions.Regex("^static_(vidrio|metal|cromo)|^puerta|^marco|jaladera|^manija");
            // ventanas («vano_…» de Blender): sus cantos son muro macizo
            var vanos = Object.FindObjectsByType<Transform>().Where(t => t.name.StartsWith("vano_")).Select(t =>
            {
                var m = System.Text.RegularExpressions.Regex.Match(t.name, @"_([nsoe])_(\d+)_(\d+)_\d+$");
                float w = int.Parse(m.Groups[2].Value) / 100f + 0.06f, h = int.Parse(m.Groups[3].Value) / 100f + 0.06f;
                return new Bounds(t.position, m.Groups[1].Value is "n" or "s" ? new Vector3(w, h, 0.34f) : new Vector3(0.34f, h, w));
            }).ToArray();
            int malas = 0;
            foreach (var sala in salas)
            {
                var fugas = new System.Collections.Generic.Dictionary<string, (int n, Vector3 donde, string que)>();
                var r = sala.rect;
                var z = gestor.zonas.First(q => q.id == sala.zona).rect;            // el edificio completo: sus muros de afuera
                float techo = sala.zona == "alberca" && !sala.id.StartsWith("vestidor") ? 3.7f : 2.5f;
                foreach (float fx in new[] { 0.15f, 0.5f, 0.85f })
                    foreach (float fz in new[] { 0.15f, 0.5f, 0.85f })
                        foreach (float y in new[] { 0.5f, 1.55f, techo })
                        {
                            var o = new Vector3(Mathf.Lerp(r.min.x, r.max.x, fx), y, Mathf.Lerp(r.min.y, r.max.y, fz));
                            if (Physics.CheckSphere(o, 0.08f, ~0, QueryTriggerInteraction.Ignore)) continue;
                            for (int i = 0; i < Rayos; i++)
                            {
                                float h = 1f - 2f * (i + 0.5f) / Rayos, ancho = Mathf.Sqrt(1f - h * h), g = i * 2.39996323f + fx * 7f + y;
                                var d = new Vector3(Mathf.Cos(g) * ancho, h, Mathf.Sin(g) * ancho);
                                string que = "nada";
                                float lejos = 60f;
                                if (Physics.Raycast(o, d, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore))
                                {
                                    var go = hit.collider.gameObject;
                                    if (go.scene.path != NbpKinder.Principal || permitidas.IsMatch(go.name) || hit.collider.GetComponentInParent<Puerta>() != null || hit.collider.GetComponentInParent<Personaje>() != null) continue;
                                    que = go.name;
                                    lejos = hit.distance;
                                    if (vanos.Any(v => v.Contains(hit.point))) continue;
                                    // el canto de una ventana o de una puerta es muro macizo, no una rendija: su cara no ve hacia el cuarto
                                    float deX = Mathf.Min(Mathf.Abs(hit.point.x - z.min.x), Mathf.Abs(hit.point.x - z.max.x)), deZ = Mathf.Min(Mathf.Abs(hit.point.z - z.min.y), Mathf.Abs(hit.point.z - z.max.y));
                                    if (go.name.StartsWith("static_tabique") && (Mathf.Abs(hit.normal.y) > 0.7f || Mathf.Abs(deX < deZ ? hit.normal.x : hit.normal.z) < 0.3f)) continue;
                                    if (Mathf.Abs(hit.point.y - 2.10f) < 0.012f || hit.point.y < 0.045f && hit.normal.y > 0.7f) continue;      // el filo del dintel y el umbral
                                }
                                // por dónde sale del edificio: donde cruza la orilla del cuarto
                                float sx = Mathf.Abs(d.x) < 1e-5f ? 99f : ((d.x > 0 ? r.max.x : r.min.x) - o.x) / d.x, sz = Mathf.Abs(d.z) < 1e-5f ? 99f : ((d.z > 0 ? r.max.y : r.min.y) - o.z) / d.z;
                                var p = o + d * Mathf.Min(Mathf.Min(sx, sz), lejos);
                                string clave = $"{Mathf.Round(p.x * 2f)}/{Mathf.Round(p.y)}/{Mathf.Round(p.z * 2f)}";
                                fugas[clave] = fugas.TryGetValue(clave, out var f) ? (f.n + 1, f.donde, f.que) : (1, p, que);
                            }
                        }
                if (fugas.Count > 0) malas++;
                Debug.Log($"[NBP] rendijas {sala.id}: {(fugas.Count == 0 ? "ninguna" : $"{fugas.Values.Sum(f => f.n)} rayos por {fugas.Count} lugares")}");
                // en coordenadas de kinder.py (z al revés)
                foreach (var f in fugas.Values.OrderByDescending(f => f.n).Take(14)) Debug.Log($"[NBP]    {f.n} en x {f.donde.x:F2} · alto {f.donde.y:F2} · z {-f.donde.z:F2} → {f.que}");
            }
            Debug.Log($"[NBP] rendijas: {salas.Length - malas} de {salas.Length} cuartos cerrados del todo");
        }
    }
}
