import Language from 'Language/Language';
import Series from 'Series/Series';
import { SeriesMatchDecision } from 'Utilities/Series/formatSeriesMatch';

interface Folder {
  language: Language;
  folder: string;
}

interface AddSeries extends Series {
  folder: string;
  folders: Folder[];
  mainTitle?: string;
  isExcluded: boolean;
  matchDecision?: SeriesMatchDecision;
  matchDistance?: number;
  matchReasons?: string[];
}

export default AddSeries;
