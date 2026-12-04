"""Sample the two published Copernicus DSM tiles for the planning drawings."""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
import rasterio
from rasterio.enums import Resampling
from rasterio.merge import merge
from rasterio.windows import Window


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("request", type=Path)
    parser.add_argument("dem_dir", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    request = json.loads(args.request.read_text())
    paths = [args.dem_dir / f"N{lat}_E008.tif" for lat in [39, 40]]
    datasets = [rasterio.open(path) for path in paths]
    try:
        step = request["gridStepDegrees"]
        array, affine = merge(datasets, bounds=request["bounds"], res=(step, step),
                              resampling=Resampling.average, nodata=-9999)
        heights = array[0]
        if np.any(heights == -9999) or not np.all(np.isfinite(heights)):
            raise ValueError("Incomplete or invalid DSM coverage; do not invent heights.")

        def sample(at):
            lon, lat = at
            ds = next((d for d in datasets if d.bounds.left <= lon < d.bounds.right
                       and d.bounds.bottom <= lat < d.bounds.top), None)
            if ds is None:
                raise ValueError(f"Point outside source tiles: {at}")
            row, col = ds.index(lon, lat)
            row = max(0, min(ds.height - 1, row))
            col = max(0, min(ds.width - 1, col))
            value = float(ds.read(1, window=Window(col, row, 1, 1))[0, 0])
            if value == ds.nodata or not np.isfinite(value):
                raise ValueError(f"Missing height at {at}")
            return round(value, 2)

        profiles = []
        for profile in request["profiles"]:
            profiles.append({**profile, "samples": [{**p, "dsmMetres": sample(p["at"])}
                                                     for p in profile["samples"]]})
        anchors = [{**p, "dsmMetres": sample(p["at"])} for p in request["anchors"]]
        sources = []
        for path, lat in zip(paths, [39, 40]):
            stem = f"Copernicus_DSM_COG_10_N{lat}_00_E008_00_DEM"
            sources.append({"file": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                            "url": f"https://copernicus-dem-30m.s3.amazonaws.com/{stem}/{stem}.tif"})
        result = {"schema": "sinis-dsm-r9", "dataset": "Copernicus DEM GLO-30 Public, AWS 2021",
                  "type": "DSM, not bare-earth DTM", "verticalDatum": "EGM2008, metres",
                  "sourceResolution": "1 arc-second, approximately 30 m latitude spacing",
                  "grid": {"width": heights.shape[1], "height": heights.shape[0],
                           "affine": list(affine)[:6], "stepDegrees": step,
                           "aggregation": "area average, approximately 200 m north-south",
                           "values": np.round(heights, 1).ravel().tolist(),
                           "minimum": round(float(np.min(heights)), 2),
                           "maximum": round(float(np.max(heights)), 2)},
                  "anchors": anchors, "profiles": profiles, "sources": sources,
                  "software": {"rasterio": rasterio.__version__, "numpy": np.__version__},
                  "note": "Observed surface heights; houses, vegetation and infrastructure are included. Not local survey data, bathymetry or designed game ground levels."}
        args.output.write_text(json.dumps(result, ensure_ascii=True, separators=(",", ":")) + "\n")
        print(json.dumps({"grid": [heights.shape[1], heights.shape[0]],
                          "range": [result["grid"]["minimum"], result["grid"]["maximum"]],
                          "anchors": anchors, "profiles": len(profiles)}))
    finally:
        for ds in datasets:
            ds.close()


if __name__ == "__main__":
    main()
