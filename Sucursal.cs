using System;
using System.Collections.Generic;
using System.Text;

namespace PM2E130138.Clases;

public class Sucursal(string nombre, Location ubicacion)
{
    public string Nombre { get; } = nombre;
    public Location Ubicacion { get; } = ubicacion;
}