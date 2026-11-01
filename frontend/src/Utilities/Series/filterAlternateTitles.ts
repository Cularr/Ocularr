import { AlternateTitle } from 'Series/Series';

function filterAlternateTitles(
  alternateTitles: AlternateTitle[],
  seriesTitle: string | null,
  useSceneNumbering: boolean,
  volumeNumber?: number,
  sceneVolumeNumber?: number
) {
  const globalTitles: AlternateTitle[] = [];
  const volumeTitles: AlternateTitle[] = [];

  if (alternateTitles) {
    alternateTitles.forEach((alternateTitle) => {
      if (
        alternateTitle.sceneOrigin === 'unknown' ||
        alternateTitle.sceneOrigin === 'unknown:tvdb'
      ) {
        return;
      }

      if (alternateTitle.sceneOrigin === 'mixed') {
        // For now filter out 'mixed' from the UI, the user will get an rejection during manual search.
        return;
      }

      const hasAltVolumeNumber =
        alternateTitle.volumeNumber !== -1 &&
        alternateTitle.volumeNumber !== undefined;
      const hasAltSceneVolumeNumber =
        alternateTitle.sceneVolumeNumber !== -1 &&
        alternateTitle.sceneVolumeNumber !== undefined;

      // Global alias that should be displayed global
      if (
        !hasAltVolumeNumber &&
        !hasAltSceneVolumeNumber &&
        alternateTitle.title !== seriesTitle &&
        (!alternateTitle.sceneOrigin || !useSceneNumbering)
      ) {
        globalTitles.push(alternateTitle);
        return;
      }

      // Global alias that should be displayed per work
      if (
        !hasAltVolumeNumber &&
        !hasAltSceneVolumeNumber &&
        alternateTitle.sceneOrigin &&
        useSceneNumbering
      ) {
        volumeTitles.push(alternateTitle);
        return;
      }

      // Apply the alternative mapping (release to scene)
      const mappedAltVolumeNumber = hasAltVolumeNumber
        ? alternateTitle.volumeNumber
        : alternateTitle.sceneVolumeNumber;
      // Select scene or tvdb on the work
      const mappedVolumeNumber =
        alternateTitle.sceneOrigin !== 'tvdb' && sceneVolumeNumber !== undefined
          ? sceneVolumeNumber
          : volumeNumber;

      if (
        mappedVolumeNumber !== undefined &&
        mappedVolumeNumber === mappedAltVolumeNumber
      ) {
        volumeTitles.push(alternateTitle);
        return;
      }
    });
  }

  if (volumeNumber === undefined) {
    return globalTitles;
  }

  return volumeTitles;
}

export default filterAlternateTitles;
