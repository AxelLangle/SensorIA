#nullable disable

using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace SensorIA.IA
{
    public class PerceptronMultiCapa
    {
        /// <summary>
        /// Número total de capas.
        /// </summary>
        public int C;
        /// <summary>
        /// Número de neuronas por capa.
        /// </summary>
        public List<int> n = new List<int>();
        /// <summary>
        /// Patrones de entrenamiento
        /// </summary>
        public double[,] x;
        /// <summary>
        /// Patrones de salida deseados.
        /// </summary>
        public double[,] s;
        /// <summary>
        /// Patrones de salida obtenidos por la red.
        /// </summary>
        public double[,] y;
        /// <summary>
        /// Número total de patrones.
        /// </summary>
        public int N;
        /// <summary>
        /// Error cuadrático medio.
        /// </summary>
        public double errorCM = 0;
        /// <summary>
        /// Error de entrenamiento.
        /// </summary>
        public double E = double.MaxValue;
        /// <summary>
        /// Error de entrenamiento por iteración.
        /// </summary>
        public double[] GraficarE;
        /// <summary>
        /// Factor de aprendizaje.
        /// </summary>
        public double alfa;
        /// <summary>
        /// Error mínimo a alcanzar.
        /// </summary>
        public double errorMinimo;
        /// <summary>
        /// Número de iteraciones.
        /// </summary>
        public int numIteraciones;
        /// <summary>
        /// Número de iteraciones realizadas al entrenar.
        /// </summary>
        public int iteracionesAlcanzadas = 0;
        /// <summary>
        /// Lista de objetos de la clase Capa.
        /// </summary>
        public List<Capa> capas = new List<Capa>();

        private double[] xmax;
        private double[] xmin;
        private double[] smax;
        private double[] smin;

        String rutaArchivo;
        /// <summary>
        /// Inicializa la red neuronal para aprendizaje o para reconocimiento
        /// </summary>
        /// <param name="rutaArchivo">Especifica la ruta del archivo. Extensión pml -> Enrenamiento. Extensión ppm -> Reconocimiento.</param>
        public PerceptronMultiCapa(String rutaArchivo)
        {
            this.rutaArchivo = rutaArchivo;

            // Se agregan los paréntesis a ToLower() y guardamos el texto completo
            string extension = System.IO.Path.GetExtension(rutaArchivo).ToLower();

            // Ya no usamos corchetes [1] porque la variable ya es un texto, no un arreglo
            if (extension == ".pml")
            {
                leerArchivoPMC(rutaArchivo);
            }
            else if (extension == ".ppm")
            {
                leerArchivoPPM(rutaArchivo);
            }
        }
        /// <summary>
        /// Lee un archivo *.pml para entrenar la red neuronal.
        /// </summary>
        /// <param name="rutaArchivo">Especifica la ruta y nombre del archivo para entrenar.</param>
        public void leerArchivoPMC(String rutaArchivo)
        {
            FileStream archivo;
            StreamReader leer;
            String arquitectura;

            archivo = new FileStream(rutaArchivo, FileMode.Open, FileAccess.Read);
            leer = new StreamReader(archivo);

            arquitectura = leer.ReadLine();
            String[] elementos = arquitectura.Split(' ');
            C = int.Parse(elementos[0]);
            alfa = double.Parse(leer.ReadLine());
            numIteraciones = int.Parse(leer.ReadLine());
            errorMinimo = double.Parse(leer.ReadLine());
            N = int.Parse(leer.ReadLine());

            for (int i = 1; i <= C; i++)
            {
                n.Add(int.Parse(elementos[i]));
            }

            x = new double[N, n[0]];
            s = new double[N, n[C - 1]];

            leer.ReadLine();

            for (int p = 0; p < N; p++)
            {
                String linea = leer.ReadLine();
                String[] patrones = linea.Split('\t');

                for (int i = 0; i < int.Parse(arquitectura.Split(' ')[1]); i++)
                {
                    x[p, i] = double.Parse(patrones[i]);
                }
            }

            leer.ReadLine();

            for (int p = 0; p < N; p++)
            {
                String linea = leer.ReadLine();
                String[] patrones = linea.Split('\t');

                for (int i = 0; i < int.Parse(arquitectura.Split(' ')[C]); i++)
                    s[p, i] = double.Parse(patrones[i]);
            }

            leer.Close();
            archivo.Close();

            crearRNAupt(N, x, s, alfa, errorMinimo, numIteraciones, arquitectura);
        }
        /// <summary>
        /// Lee un archivo *.pml para reconocer un nuevo patron.
        /// </summary>
        /// <param name="rutaArchivo">Especifica la ruta del archivo para cargar pesos y umbrales.</param>
        public void leerArchivoPPM(String rutaArchivo)
        {
            FileStream archivos;
            StreamReader leer;

            int c, j;
            String arquitectura;

            archivos = new FileStream(rutaArchivo, FileMode.Open, FileAccess.Read);
            leer = new StreamReader(archivos);

            arquitectura = leer.ReadLine();
            String[] elementos = arquitectura.Split(' ');
            C = int.Parse(elementos[0]);

            for (int i = 1; i <= C; i++)
            {
                n.Add(int.Parse(elementos[i]));
            }

            //Variables para almacenar los valores máximos y mínimos de entrada y salida
            xmax = new double[n[0]];
            xmin = new double[n[0]];
            smax = new double[n[C - 1]];
            smin = new double[n[C - 1]];

            //Se lee la segunda línea que corresponde a los valores máximos y mínimos
            //de los patrones de entrada
            String texto = leer.ReadLine();
            String[] datos = texto.Split(' ');
            j = 0;
            for (int i = 0; i < n[0]; i++)
            {
                xmax[i] = Convert.ToDouble(datos[j]);
                xmin[i] = Convert.ToDouble(datos[j + 1]);
                j += 2;
            }

            //Se lee la tercera línea que corresponde a los valores máximos y mínimos
            //de los patrones de salida
            texto = leer.ReadLine();
            datos = texto.Split(' ');
            j = 0;
            for (int i = 0; i < n[C - 1]; i++)
            {
                smax[i] = Convert.ToDouble(datos[j]);
                smin[i] = Convert.ToDouble(datos[j + 1]);
                j += 2;
            }

            texto = leer.ReadLine();

            crearRNAupt(arquitectura);

            //A partir de esta línea se leen los pesos
            for (c = 0; c < C - 1; c++)
                for (j = 0; j < n[c]; j++)
                    for (int i = 0; i < n[c + 1]; i++)
                        capas[c].neuronas[j].w[i] = Convert.ToDouble(leer.ReadLine());

            texto = leer.ReadLine();

            //Apartir de esta línea se leen los umbrales
            for (c = 1; c <= C - 1; c++)
                for (int i = 0; i < n[c]; i++)
                    capas[c].neuronas[i].u = Convert.ToDouble(leer.ReadLine());
            leer.Close();
        }
        /// <summary>
        /// Agrega objetos de la clase Capas.
        /// </summary>
        public void agregarCapas()
        {
            for (int c = 0; c < C; c++)
            {
                int tipoCapa;
                if (c == 0)
                    tipoCapa = 0;
                else if (c == C - 1)
                    tipoCapa = 2;
                else
                    tipoCapa = 1;

                if (c < C - 1)
                {
                    Capa capa = new Capa(tipoCapa, c, n[c], n[c + 1]);
                    capas.Add(capa);
                }
                else
                {
                    Capa capa = new Capa(tipoCapa, c, n[c], 0);
                    capas.Add(capa);
                }
            }
        }
        /// <summary>
        /// Crea todo el especio de estados entre capas.
        /// </summary>
        public void crearEspacioEstados()
        {
            for (int c = 0; c < C - 1; c++)
            {
                for (int i = 0; i < n[c + 1]; i++)
                {
                    for (int j = 0; j < n[c]; j++)
                    {
                        capas[c].neuronas[j].neuronaSiguiente.Add(capas[c + 1].neuronas[i]);
                        capas[c + 1].neuronas[i].neuronaAnterior.Add(capas[c].neuronas[j]);
                    }
                }
            }
        }
        /// <summary>
        /// Desnormaliza los patrones de salida.
        /// </summary>
        public void desnormalizarSalidas()
        {
            for (int p = 0; p < N; p++)
            {
                propagar(p);
                for (int i = 0; i < n[C - 1]; i++)
                {
                    //y[p, i] = Math.Round(capas[C - 1].neuronas[i].a * (smax[i] - smin[i]) + smin[i], 0);
                    y[p, i] = capas[C - 1].neuronas[i].a * (smax[i] - smin[i]) + smin[i];
                }
            }
        }
        /// <summary>
        /// Entrena la red neuronal.
        /// </summary>
        public void entrenar()
        {
            int contador = 0;
            GraficarE = new double[numIteraciones];

            while (E >= errorMinimo && contador < numIteraciones)
            {
                errorCM = 0;
                for (int p = 0; p < N; p++)
                {
                    propagar(p);
                    errorCM += calcularErrorCM(p);
                    retroPropagar(p);
                }
                E = (1.0 / N) * errorCM;
                GraficarE[contador] = E;

                contador++;
            }
            iteracionesAlcanzadas = contador;
            for (int p = 0; p < N; p++)
            {
                propagar(p);
                for (int i = 0; i < n[C - 1]; i++)
                {
                    y[p, i] = capas[C - 1].neuronas[i].a;
                }
            }
            guardarPesos(rutaArchivo);
            desnormalizarSalidas();
        }
        /// <summary>
        /// Reconoce un patron.
        /// </summary>
        /// <param name="x">Patron a reconocer.</param>
        public void reconocer(double[] x)
        {
            this.x = new double[1, x.Length];
            this.y = new double[1, n[C - 1]];

            //Se normalizan los patrones de entrada y de salida
            for (int i = 0; i < n[0]; i++)
            {
                this.x[0, i] = (x[i] - xmin[i]) / (xmax[i] - xmin[i]);
            }

            propagar(0);
            for (int i = 0; i < n[C - 1]; i++)
            {
                y[0, i] = Math.Round(capas[C - 1].neuronas[i].a * (smax[i] - smin[i]) + smin[i], 0);
            }
        }
        /// <summary>
        /// Progpaga un patron específoco hasta la capa de salida.
        /// </summary>
        /// <param name="p">Esecifica el número de patron a propagar.</param>
        public void propagar(int p)
        {
            int c = 0;
            capas[c].calcularActivacion(p, x);

            for (c = 1; c < C; c++)
            {
                capas[c].calcularActivacion();
            }
        }
        /// <summary>
        /// Calcula el error cuadrático medio.
        /// </summary>
        /// <param name="p">Especifica el número de patron.</param>
        /// <returns></returns>
        public double calcularErrorCM(int p)
        {
            double suma = 0;
            for (int i = 0; i < n[C - 1]; i++)
            {
                suma += Math.Pow(s[p, i] - capas[C - 1].neuronas[i].a, 2);
            }
            return 0.5 * suma;
        }
        /// <summary>
        /// Calcula los valores delta de cada neurona.
        /// </summary>
        /// <param name="p">Especifica el número de patrón.</param>
        public void retroPropagar(int p)
        {
            int c = C - 1;

            capas[c].calcularDelta(p, s);

            for (c = C - 2; c > 0; c--)
            {
                capas[c].calcularDelta();
            }

            for (c = 1; c < C; c++)
            {
                capas[c].actualizar(alfa);
            }
        }
        /// <summary>
        /// Crea la red neuronal.
        /// </summary>
        /// <param name="N">Especifica el número total de patrones.</param>
        /// <param name="x">Especifica los patrones de entrada para entrenar.</param>
        /// <param name="s">Especifica los patrones de salida deseados para entrenar.</param>
        /// <param name="alfa">Especifica el factor de aprendizaje.</param>
        /// <param name="errorMinimo">Especifica el error mínimo a alcanzar.</param>
        /// <param name="numIteraciones">Especifica el número de iteraciones a realizar.</param>
        /// <param name="arquitectura">Especifica la arquitectura de la red.</param>
        public void crearRNAupt(int N, double[,] x, double[,] s, double alfa, double errorMinimo, int numIteraciones, String arquitectura)
        {
            this.N = N;
            this.x = x;
            this.s = s;
            this.alfa = alfa;
            this.errorMinimo = errorMinimo;
            this.numIteraciones = numIteraciones;
            int i, p;

            String[] elemento = arquitectura.Split(' ');
            this.C = int.Parse(elemento[0]);

            for (int c = 1; c < elemento.Length; c++)
            {
                n.Add(int.Parse(elemento[c]));
            }

            y = new double[N, n[C - 1]];

            //Variables para almacenar los valores máximos y mínimos de entrada y salida
            xmax = new double[n[0]];
            xmin = new double[n[0]];
            smax = new double[n[C - 1]];
            smin = new double[n[C - 1]];

            for (i = 0; i < n[0]; i++)
            {
                xmax[i] = 0;
                xmin[i] = 10000;
            }

            for (i = 0; i < n[C - 1]; i++)
            {
                smax[i] = 0;
                smin[i] = 10000;
            }

            //Se encuentras los valores máximos y mínimos de x
            for (i = 0; i < n[0]; i++)
            {
                for (p = 0; p < N; p++)
                {
                    if (xmax[i] < x[p, i])
                    {
                        xmax[i] = x[p, i];
                    }
                    if (xmin[i] > x[p, i])
                    {
                        xmin[i] = x[p, i];
                    }
                }
            }

            //Se encuentran los valores máximos y mínimos de las salidas deseadas.
            for (i = 0; i < n[C - 1]; i++)
            {
                for (p = 0; p < N; p++)
                {
                    if (smax[i] < s[p, i])
                    {
                        smax[i] = s[p, i];
                    }
                    if (smin[i] > s[p, i])
                    {
                        smin[i] = s[p, i];
                    }
                }
            }

            //Se normalizan los patrones de entrada y de salida
            for (i = 0; i < n[0]; i++)
            {
                for (p = 0; p < N; p++)
                {
                    x[p, i] = (x[p, i] - xmin[i]) / (xmax[i] - xmin[i]);
                }
            }

            for (i = 0; i < n[C - 1]; i++)
            {
                for (p = 0; p < N; p++)
                {
                    s[p, i] = (s[p, i] - smin[i]) / (smax[i] - smin[i]);
                }
            }

            agregarCapas();

            crearEspacioEstados();
        }
        /// <summary>
        /// Crea la red neuronal para reconocer.
        /// </summary>
        /// <param name="arquitectura">Especifica la arquitectura de la red neurona.</param>
        public void crearRNAupt(String arquitectura)
        {
            String[] elemento = arquitectura.Split(' ');
            this.C = int.Parse(elemento[0]);
            n.Clear();
            for (int c = 1; c < elemento.Length; c++)
            {
                n.Add(int.Parse(elemento[c]));
            }

            y = new double[N, n[C - 1]];

            agregarCapas();

            crearEspacioEstados();
        }
        /// <summary>
        /// Guarda los pesos entrenados por la red.
        /// </summary>
        /// <param name="rutaArchivo">Especifica la ruta del archivo donde se guardarán los pesos y umbrales.</param>
        private void guardarPesos(String rutaArchivo)
        {
            string rutaPpm = System.IO.Path.ChangeExtension(rutaArchivo, ".ppm");

            FileStream pesos = new FileStream(rutaPpm, FileMode.OpenOrCreate, FileAccess.Write);
            StreamWriter escribir = new StreamWriter(pesos);
            int i, j, c, p;

            escribir.Write("{0}", C);

            for (i = 1; i <= C; i++)
            {
                escribir.Write(" {0}", n[i - 1]);
            }

            escribir.WriteLine();

            for (i = 0; i < n[0]; i++)
            {
                escribir.Write("{0} {1} ", xmax[i], xmin[i]);
            }

            escribir.WriteLine();

            for (i = 0; i < n[C - 1]; i++)
            {
                escribir.Write("{0} {1} ", smax[i], smin[i]);
            }

            escribir.WriteLine();
            escribir.WriteLine();

            //Almacenar en el archivo los pesos.
            for (c = 0; c < C - 1; c++)
                for (j = 0; j < n[c]; j++)
                    for (i = 0; i < n[c + 1]; i++)
                        escribir.WriteLine("{0}", capas[c].neuronas[j].w[i]);

            escribir.WriteLine();

            for (c = 1; c < C; c++)
                for (i = 0; i < n[c]; i++)
                    escribir.WriteLine("{0}", capas[c].neuronas[i].u);

            escribir.WriteLine();

            //Escribir en el archivo la comparación de los valores deseados y obtenidos de la red
            for (i = 0; i < n[C - 1]; i++)
                escribir.Write("y[{0}]\t\ts[{1}]", i, i);

            escribir.WriteLine();

            escribir.WriteLine();


            for (p = 0; p < N; p++)
            {
                for (i = 0; i < n[C - 1]; i++)
                {
                    escribir.Write("{0}\t{1} ", y[p, i], s[p, i]);
                }
                escribir.WriteLine();
            }

            escribir.Close();
        }
    }
    /// <summary>
    /// Clase que representa una capa del perceptrón multicapa.
    /// </summary>
    public class Capa
    {
        /// <summary>
        /// Número de capa.
        /// </summary>
        public int numCapa;
        /// <summary>
        /// Número de neurona en la capa.
        /// </summary>
        public int numNeuronas;
        /// <summary>
        /// Número de neuronas de la capa siguiente.
        /// </summary>
        public int numNeuronasCapaSiguiente;
        /// <summary>
        /// Indica el tipo de capa. 0 = entrada, 1 = oculta o 2 = salida.
        /// </summary>
        public int tipoCapa;
        /// <summary>
        /// Lista de objetos de la clase neurona.
        /// </summary>
        public List<Neurona> neuronas = new List<Neurona>();
        /// <summary>
        /// Inicia un objeto de la clase capa.
        /// </summary>
        public Capa(int tipoCapa, int numCapa, int numNeuronas, int numNeuronasCapaSiguiente)
        {
            this.numCapa = numCapa;
            this.numNeuronas = numNeuronas;
            this.tipoCapa = tipoCapa;
            this.numNeuronasCapaSiguiente = numNeuronasCapaSiguiente;
            agregarNeuronas(numNeuronas);
        }
        /// <summary>
        /// Agrega las neuronas que se requieran a la capa.
        /// </summary>
        public void agregarNeuronas(int numNeuronas)
        {
            for (int i = 0; i < numNeuronas; i++)
            {
                Neurona neurona = new Neurona("" + numCapa + "," + i, numNeuronasCapaSiguiente, tipoCapa);
                neuronas.Add(neurona);
            }
        }
        /// <summary>
        /// Calcula la activación de cada neurona de la capa de entrada.
        /// </summary>
        public void calcularActivacion(int p, double[,] x)
        {
            for (int i = 0; i < neuronas.Count; i++)
            {
                neuronas[i].a = x[p, i];
            }
        }
        /// <summary>
        /// Calcula la activación de las neuronas de las capas ocultas y de las de salida
        /// </summary>
        public void calcularActivacion()
        {
            for (int i = 0; i < numNeuronas; i++)
            {
                double suma = 0;
                for (int j = 0; j < neuronas[i].neuronaAnterior.Count; j++)
                {
                    suma += neuronas[i].neuronaAnterior[j].a * neuronas[i].neuronaAnterior[j].w[i];
                }
                suma += neuronas[i].u;
                neuronas[i].a = funcionActivacionSigmoidal(suma);
            }
        }
        /// <summary>
        /// Calcula la función de activación sigmoidal de un valor dado.
        /// </summary>
        public double funcionActivacionSigmoidal(double x)
        {
            x = 1 / (1 + Math.Exp(-x));
            return x;
        }
        /// <summary>
        /// Calcula los valores delta de la capa de salida.
        /// </summary>
        public void calcularDelta(int p, double[,] s)
        {
            for (int i = 0; i < numNeuronas; i++)
            {
                neuronas[i].delta = -1.0 * (s[p, i] - neuronas[i].a) * neuronas[i].a * (1 - neuronas[i].a);
            }
        }
        /// <summary>
        /// Calcula los valore delta de la última capa oculta, hasta la primera capa oculta.
        /// </summary>
        public void calcularDelta()
        {
            for (int j = 0; j < numNeuronas; j++)
            {
                double suma = 0;
                for (int i = 0; i < neuronas[j].neuronaSiguiente.Count; i++)
                {
                    suma += neuronas[j].neuronaSiguiente[i].delta * neuronas[j].w[i];
                }
                neuronas[j].delta = neuronas[j].a * (1 - neuronas[j].a) * suma;
            }
        }
        /// <summary>
        /// Actualiza los pesos y umbrales de toda la red.
        /// </summary>
        public void actualizar(double alfa)
        {
            for (int i = 0; i < numNeuronas; i++)
            {
                for (int j = 0; j < neuronas[i].neuronaAnterior.Count; j++)
                {
                    neuronas[i].neuronaAnterior[j].w[i] = neuronas[i].neuronaAnterior[j].w[i] - (alfa * neuronas[i].delta * neuronas[i].neuronaAnterior[j].a);
                }
                neuronas[i].u = neuronas[i].u - alfa * neuronas[i].delta;
            }
        }
    }
    /// <summary>
    /// Clase que reprsenta una neurona del perceptrón multicapa.
    /// </summary>
    public class Neurona
    {
        /// <summary>
        /// Nombre de la neurona.
        /// </summary>
        public String nombre;
        /// <summary>
        /// Activación.
        /// </summary>
        public double a;
        /// <summary>
        /// Umbral.
        /// </summary>
        public double u;
        /// <summary>
        /// Lista de pesos a la siguiente capa.
        /// </summary>
        public List<double> w = new List<double>();
        /// <summary>
        /// Delta.
        /// </summary>
        public double delta;
        /// <summary>
        /// Lista de neuronas de la capa siguiente.
        /// </summary>
        public List<Neurona> neuronaSiguiente = new List<Neurona>();
        /// <summary>
        /// Lista de neuronas de la capa anterior.
        /// </summary>
        public List<Neurona> neuronaAnterior = new List<Neurona>();

        Random rand = new Random();
        /// <summary>
        /// Crea una neurona.
        /// </summary>
        public Neurona(String nombre, int numNeuronasCapaSiguiente, int tipoCapa)
        {
            this.nombre = nombre;

            if (tipoCapa == 0)  //Es capa de entrada.
            {
                for (int i = 0; i < numNeuronasCapaSiguiente; i++)
                    w.Add(rand.NextDouble());
            }
            else if (tipoCapa == 1) //Es capa oculta.
            {
                for (int i = 0; i < numNeuronasCapaSiguiente; i++)
                    w.Add(rand.NextDouble());
                u = rand.NextDouble();
            }
            else if (tipoCapa == 2) //Es capa de salida
            {
                u = rand.NextDouble();
            }
        }
    }
}
