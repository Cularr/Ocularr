import React, { useCallback, useMemo } from 'react';
import {
  AddSeriesOptions,
  setAddSeriesOption,
  useAddSeriesLanguage,
  useAddSeriesOptions,
} from 'AddSeries/addSeriesOptionsStore';
import EnhancedSelectInput, {
  EnhancedSelectInputValue,
} from 'Components/Form/Select/EnhancedSelectInput';
import LanguageSelectInput from 'Components/Form/Select/LanguageSelectInput';
import MonitorWorksSelectInput from 'Components/Form/Select/MonitorWorksSelectInput';
import OrderSelectInput from 'Components/Form/Select/OrderSelectInput';
import QualityProfileSelectInput from 'Components/Form/Select/QualityProfileSelectInput';
import Button from 'Components/Link/Button';
import { kinds } from 'Helpers/Props';
import Language from 'Language/Language';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import styles from './ImportSeriesDefaults.module.css';

const HIDE_HINT = { includeHint: false };

interface ImportSeriesDefaultsProps {
  isApplyDisabled: boolean;
  onApplyDefaults: () => void;
}

function ImportSeriesDefaults({
  isApplyDisabled,
  onApplyDefaults,
}: ImportSeriesDefaultsProps) {
  const { monitor, qualityProfileId, volumeFolder, ordering } =
    useAddSeriesOptions();
  const language = useAddSeriesLanguage();

  const volumeFolderOptions: EnhancedSelectInputValue<boolean>[] = useMemo(
    () => [
      { key: true, value: translate('Yes') },
      { key: false, value: translate('No') },
    ],
    []
  );

  const handleInputChange = useCallback(
    ({
      name,
      value,
    }: InputChanged<string | number | boolean | number[] | Language>) => {
      setAddSeriesOption(name as keyof AddSeriesOptions, value);
    },
    []
  );

  return (
    <div className={styles.defaultsBar}>
      <div className={styles.defaultsContent}>
        <div className={styles.defaultsIdentity}>
          <div className={styles.defaultsTitle}>{translate('Defaults')}</div>
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>{translate('Monitor')}</div>
          <MonitorWorksSelectInput
            name="monitor"
            value={monitor}
            modalTitle={translate('Monitor')}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>
            {translate('QualityProfile')}
          </div>
          <QualityProfileSelectInput
            name="qualityProfileId"
            value={qualityProfileId}
            modalTitle={translate('QualityProfile')}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>{translate('SeriesType')}</div>
          <OrderSelectInput
            name="ordering"
            value={ordering}
            modalTitle={translate('SeriesType')}
            selectedValueOptions={HIDE_HINT}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>
            {translate('MetadataLanguage')}
          </div>
          <LanguageSelectInput
            name="language"
            value={language}
            modalTitle={translate('MetadataLanguage')}
            includeAny={false}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>{translate('SeasonFolder')}</div>
          <EnhancedSelectInput
            name="volumeFolder"
            value={volumeFolder}
            modalTitle={translate('SeasonFolder')}
            values={volumeFolderOptions}
            onChange={handleInputChange}
          />
        </div>

        <Button
          className={styles.applyButton}
          kind={kinds.DEFAULT}
          isDisabled={isApplyDisabled}
          onPress={onApplyDefaults}
        >
          {translate('ApplyToSelected')}
        </Button>
      </div>
    </div>
  );
}

export default ImportSeriesDefaults;
