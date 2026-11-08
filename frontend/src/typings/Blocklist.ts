import ModelBase from 'App/ModelBase';
import DownloadProtocol from 'DownloadClient/DownloadProtocol';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import Series from 'Series/Series';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';

interface Blocklist extends ModelBase {
  seriesId: number;
  workIds: number[];
  languages: Language[];
  quality: QualityModel;
  customFormats: CustomFormat[];
  date: string;
  protocol: DownloadProtocol;
  sourceTitle: string;
  indexer?: string;
  message?: string;
  source?: string;
  series: Series;
}

export default Blocklist;
