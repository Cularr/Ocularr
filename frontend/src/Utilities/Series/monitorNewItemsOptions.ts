import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import translate from 'Utilities/String/translate';

const monitorNewItemsOptions: EnhancedSelectInputValue<string>[] = [
  {
    key: 'all',
    get value() {
      return translate('MonitorAllVolumes');
    },
  },
  {
    key: 'inEdition',
    get value() {
      return translate('MonitorNewWorksInEdition');
    },
  },
  {
    key: 'none',
    get value() {
      return translate('MonitorNoNewVolumes');
    },
  },
];

export default monitorNewItemsOptions;
