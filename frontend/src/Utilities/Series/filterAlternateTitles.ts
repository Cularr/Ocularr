import { AlternateTitle } from 'Series/Series';

function filterAlternateTitles(
  alternateTitles: AlternateTitle[],
  seriesTitle: string | null
) {
  return alternateTitles.filter(
    (alternateTitle) => alternateTitle.title !== seriesTitle
  );
}

export default filterAlternateTitles;
