import React, { useCallback, useEffect, useMemo, useState } from 'react';
import AddSeries from 'AddSeries/AddSeries';
import {
  AddSeriesOptions,
  setAddSeriesOption,
  useAddSeriesOptions,
} from 'AddSeries/addSeriesOptionsStore';
import OrderPopoverContent from 'AddSeries/OrderPopoverContent';
import SeriesMonitoringOptionsPopoverContent from 'AddSeries/SeriesMonitoringOptionsPopoverContent';
import { useAppDimension } from 'App/appStore';
import CheckInput from 'Components/Form/CheckInput';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { LanguageSelectInputOnChangeProps } from 'Components/Form/Select/LanguageSelectInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Popover from 'Components/Tooltip/Popover';
import { icons, inputTypes, kinds, tooltipPositions } from 'Helpers/Props';
import Language, { DEFAULT_LANGUAGE } from 'Language/Language';
import { useLanguageById } from 'Language/useLanguages';
import { Order } from 'Series/Series';
import SeriesPoster from 'Series/SeriesPoster';
import { useMetadataSourceSettingsValues } from 'Settings/MetadataSource/useMetadataSourceSettings';
import { useIsWindows } from 'System/Status/useSystemStatus';
import { InputChanged } from 'typings/inputs';
import selectSettings from 'Utilities/selectSettings';
import translate from 'Utilities/String/translate';
import { useAddSeries } from './useAddSeries';
import styles from './AddNewSeriesModalContent.module.css';

export interface AddNewSeriesModalContentProps {
  series: AddSeries;
  initialOrdering: Order;
  onModalClose: () => void;
}

function AddNewSeriesModalContent({
  series,
  initialOrdering,
  onModalClose,
}: AddNewSeriesModalContentProps) {
  const {
    title: lookupTitle,
    originalTitle,
    year,
    overview: lookupOverview,
    images,
    volumeTypes,
    translations,
    folder: originalFolder,
    folders,
  } = series;
  const options = useAddSeriesOptions();
  const { preferredMetadataLanguage } = useMetadataSourceSettingsValues();
  const resolvedLanguage = useLanguageById(preferredMetadataLanguage);
  const [language, setLanguage] = useState<Language>(
    resolvedLanguage ?? DEFAULT_LANGUAGE
  );

  useEffect(() => {
    if (resolvedLanguage) {
      setLanguage(resolvedLanguage);
    }
  }, [resolvedLanguage]);

  const handleLanguageChange = useCallback(
    ({ value }: LanguageSelectInputOnChangeProps) => {
      setLanguage(value as Language);
    },
    []
  );

  const isSmallScreen = useAppDimension('isSmallScreen');
  const isWindows = useIsWindows();

  const { isAdding, addError, addSeries } = useAddSeries();

  const { settings, validationErrors, validationWarnings } = useMemo(() => {
    return selectSettings(options, {}, addError);
  }, [options, addError]);

  const [ordering, setOrdering] = useState<Order>(
    initialOrdering === 'hierarchical'
      ? settings.ordering.value
      : initialOrdering
  );
  const [volumeType, setVolumeType] = useState(
    () =>
      volumeTypes.find((s) => s.type === 'official')?.type ??
      volumeTypes[0]?.type ??
      'official'
  );

  const {
    monitor,
    qualityProfileId,
    rootFolderPath,
    searchForCutoffUnmetChapters,
    searchForMissingChapters,
    volumeFolder,
    ordering: orderingSetting,
    tags,
  } = settings;

  const translation = translations.find((t) => t.language.id === language.id);
  const title = translation?.title ?? originalTitle ?? lookupTitle;
  const overview = translation?.overview ?? lookupOverview;
  const folder =
    folders.find((f) => f.language.id === language.id)?.folder ??
    originalFolder;

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged<string | number | boolean | number[]>) => {
      setAddSeriesOption(name as keyof AddSeriesOptions, value);
    },
    []
  );

  const handleVolumeTypeChange = useCallback(
    ({ value }: InputChanged<string>) => {
      setVolumeType(value);
    },
    []
  );

  const handleQualityProfileIdChange = useCallback(
    ({ value }: InputChanged<string | number>) => {
      setAddSeriesOption('qualityProfileId', value as number);
    },
    []
  );

  const handleAddSeriesPress = useCallback(() => {
    addSeries({
      ...series,
      rootFolderPath: rootFolderPath.value,
      addOptions: {
        monitor: monitor.value,
        searchForMissingChapters: searchForMissingChapters.value,
        searchForCutoffUnmetChapters: searchForCutoffUnmetChapters.value,
      },
      qualityProfileId: qualityProfileId.value,
      ordering,
      volumeType,
      language,
      volumeFolder: volumeFolder.value,
      tags: tags.value,
    });
  }, [
    series,
    ordering,
    volumeType,
    rootFolderPath,
    language,
    monitor,
    qualityProfileId,
    volumeFolder,
    searchForMissingChapters,
    searchForCutoffUnmetChapters,
    tags,
    addSeries,
  ]);

  useEffect(() => {
    setOrdering(orderingSetting.value);
  }, [orderingSetting]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {title}

        {!title.includes(String(year)) && year ? (
          <span className={styles.year}>({year})</span>
        ) : null}
      </ModalHeader>

      <ModalBody>
        <div className={styles.container}>
          {isSmallScreen ? null : (
            <SeriesPoster
              className={styles.poster}
              images={images}
              size={250}
              lazy={false}
              title={title}
            />
          )}

          <div className={styles.info}>
            {overview ? <p className={styles.intro}>{overview}</p> : null}

            <Form
              validationErrors={validationErrors}
              validationWarnings={validationWarnings}
            >
              <FormRow>
                <FormLabel>{translate('RootFolder')}</FormLabel>
                <FormInputHelpText
                  text={translate('AddNewSeriesRootFolderHelpText', {
                    folder,
                  })}
                />
                <FormInput
                  type={inputTypes.ROOT_FOLDER_SELECT}
                  name="rootFolderPath"
                  valueOptions={{
                    seriesFolder: folder,
                    isWindows,
                  }}
                  selectedValueOptions={{
                    seriesFolder: folder,
                    isWindows,
                  }}
                  onChange={handleInputChange}
                  {...rootFolderPath}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('Tags')}</FormLabel>

                <FormInput
                  type={inputTypes.TAG}
                  name="tags"
                  onChange={handleInputChange}
                  {...tags}
                />
              </FormRow>

              <FormRow>
                <FormLabel>
                  {translate('Monitor')}

                  <Popover
                    anchor={
                      <Icon className={styles.labelIcon} name={icons.INFO} />
                    }
                    title={translate('MonitoringOptions')}
                    body={<SeriesMonitoringOptionsPopoverContent />}
                    position={tooltipPositions.RIGHT}
                  />
                </FormLabel>

                <FormInput
                  type={inputTypes.MONITOR_WORKS_SELECT}
                  name="monitor"
                  onChange={handleInputChange}
                  {...monitor}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('SeasonFolder')}</FormLabel>

                <FormInput
                  type={inputTypes.CHECK}
                  name="volumeFolder"
                  onChange={handleInputChange}
                  {...volumeFolder}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('QualityProfile')}</FormLabel>

                <FormInput
                  type={inputTypes.QUALITY_PROFILE_SELECT}
                  name="qualityProfileId"
                  onChange={handleQualityProfileIdChange}
                  {...qualityProfileId}
                />
              </FormRow>

              <FormRow>
                <FormLabel>
                  {translate('SeriesType')}

                  <Popover
                    anchor={
                      <Icon className={styles.labelIcon} name={icons.INFO} />
                    }
                    title={translate('SeriesTypes')}
                    body={<OrderPopoverContent />}
                    position={tooltipPositions.RIGHT}
                  />
                </FormLabel>
                <FormInputHelpText text={translate('SeriesTypesHelpText')} />
                <FormInput
                  type={inputTypes.ORDER_SELECT}
                  name="ordering"
                  onChange={handleInputChange}
                  {...orderingSetting}
                  value={ordering}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('Language')}</FormLabel>

                <FormInputHelpText text={translate('SeriesLanguageHelpText')} />
                <FormInput
                  type={inputTypes.LANGUAGE_SELECT}
                  name="language"
                  value={language}
                  includeAny={false}
                  onChange={handleLanguageChange}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('SeasonType')}</FormLabel>

                <FormInputHelpText text={translate('SeasonTypeHelpText')} />
                <FormInput
                  type={inputTypes.VOLUME_TYPE_SELECT}
                  name="volumeType"
                  value={volumeType}
                  volumeTypes={volumeTypes}
                  includeNoChange={false}
                  includeMixed={false}
                  onChange={handleVolumeTypeChange}
                />
              </FormRow>
            </Form>
          </div>
        </div>
      </ModalBody>

      <ModalFooter className={styles.modalFooter}>
        <div className={styles.searchOptions}>
          <span className={styles.searchLabel}>{translate('Search')}</span>

          <CheckInput
            containerClassName={styles.searchOption}
            name="searchForMissingChapters"
            helpText={translate('Missing')}
            onChange={handleInputChange}
            {...searchForMissingChapters}
          />

          <CheckInput
            containerClassName={styles.searchOption}
            name="searchForCutoffUnmetChapters"
            helpText={translate('CutoffUnmet')}
            onChange={handleInputChange}
            {...searchForCutoffUnmetChapters}
          />
        </div>

        <div className={styles.actions}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <SpinnerErrorButton
            className={styles.addButton}
            kind={kinds.PRIMARY}
            isSpinning={isAdding}
            error={addError}
            onPress={handleAddSeriesPress}
          >
            {translate('AddSeriesWithTitle', { title })}
          </SpinnerErrorButton>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

export default AddNewSeriesModalContent;
