import Language from 'Language/Language';
import Series from 'Series/Series';
import { SeriesMatchDecision } from 'Utilities/Series/formatSeriesMatch';

interface Folder {
  language: Language;
  folder: string;
  folderOptions: string[];
}

interface AddSeries extends Series {
  folder: string;
  folderOptions: string[];
  folders: Folder[];
  mainTitle?: string;
  mainOverview?: string;
  isExcluded: boolean;
  matchDecision?: SeriesMatchDecision;
  matchDistance?: number;
  matchReasons?: string[];
}

export default AddSeries;
