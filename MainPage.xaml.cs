using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;
using PM2E130138.Clases;

namespace PM2E130138;

public partial class MainPage : ContentPage
{
    private const string EtiquetaUsuario = "Estoy aquí";
    private static readonly Location Juticalpa = new(14.6667, -86.2167);

    private readonly Sucursal[] sucursales =
    [
        new("Tegucigalpa", new Location(14.0723, -87.1921)),
        new("Juticalpa", Juticalpa),
        new("Catacamas", new Location(14.8333, -85.8833))
    ];

    private Location? miPosicion;

    public MainPage()
    {
        InitializeComponent();
        sucursales.ToList().ForEach(s => AgregarPin(s.Nombre, s.Ubicacion));
        MoverMapa(Juticalpa, 80);
    }

    private void AgregarPin(string texto, Location punto) =>
        mapa.Pins.Add(new Pin { Label = texto, Location = punto, Type = PinType.Place });

    private void MoverMapa(Location centro, double km) =>
        mapa.MoveToRegion(MapSpan.FromCenterAndRadius(centro, Distance.FromKilometers(km)));

    private async Task<Location?> ObtenerPosicionAsync()
    {
        try
        {
            if (await Permissions.RequestAsync<Permissions.LocationWhenInUse>() != PermissionStatus.Granted)
                throw new PermissionException("Sin permiso");

            // Reactiva el punto azul después de dar el permiso
            mapa.IsShowingUser = false;
            mapa.IsShowingUser = true;

            lblEstado.Text = "Buscando señal...";
            var posicion = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10)));

            lblEstado.Text = posicion is null
                ? "Ubicación no disponible, intenta otra vez."
                : $"Latitud {posicion.Latitude:F4} | Longitud {posicion.Longitude:F4}";

            if (posicion is not null) miPosicion = posicion;
            return posicion;
        }
        catch (Exception ex)
        {
            lblEstado.Text = ex switch
            {
                FeatureNotEnabledException => "Activa el GPS del teléfono.",
                FeatureNotSupportedException => "El dispositivo no cuenta con GPS.",
                PermissionException => "No diste permiso de ubicación.",
                _ => $"Ocurrió un error: {ex.Message}"
            };
            return null;
        }
    }

    private async void OnUbicarClicked(object? sender, EventArgs e)
    {
        if (await ObtenerPosicionAsync() is not Location posicion) return;

        var anterior = mapa.Pins.FirstOrDefault(p => p.Label == EtiquetaUsuario);
        if (anterior is not null) mapa.Pins.Remove(anterior);

        AgregarPin(EtiquetaUsuario, posicion);
        MoverMapa(posicion, 1);
    }

    private async void OnBuscarClicked(object? sender, EventArgs e)
    {
        if (await ObtenerPosicionAsync() is not Location posicion) return;

        var cercana = sucursales
            .Select(s => new
            {
                s.Nombre,
                Km = Location.CalculateDistance(posicion, s.Ubicacion, DistanceUnits.Kilometers)
            })
            .MinBy(x => x.Km)!;

        lblDistancia.Text = $"Más cercana: {cercana.Nombre} a {cercana.Km:N1} km";

        // La app mide en línea recta. Un repartidor va por la carretera, que tiene
        // curvas, desvíos y calles de un sentido, así que el recorrido real es mayor.
        var (mensaje, fondo) = cercana.Km switch
        {
            <= 25 => ("Entrega gratis (≤ 25 km)", "#DCFCE7"),
            <= 100 => ("Entrega con costo (≤ 100 km)", "#FEF3C7"),
            _ => ("Fuera de cobertura (> 100 km)", "#FEE2E2")
        };

        lblCobertura.Text = mensaje;
        lblCobertura.BackgroundColor = Color.FromArgb(fondo);
    }

    private void OnZoomClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: string km })
            MoverMapa(miPosicion ?? Juticalpa, double.Parse(km));
    }
}