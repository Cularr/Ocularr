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
import Markdown from 'Components/Markdown/Markdown';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Popover from 'Components/Tooltip/Popover';
import { icons, inputTypes, kinds, tooltipPositions } from 'Helpers/Props';
import Language, { DEFAULT_LANGUAGE } from 'Language/Language';
import { useLanguageById } from 'Language/useLanguages';
import useRootFolders from 'RootFolder/useRootFolders';
import { Order } from 'Series/Series';
import SeriesFolderInputs from 'Series/SeriesFolderInputs';
import SeriesPoster from 'Series/SeriesPoster';
import { useMetadataSourceSettingsValues } from 'Settings/MetadataSource/useMetadataSourceSettings';
import { useIsWindows } from 'System/Status/useSystemStatus';
import { InputChanged } from 'typings/inputs';
import selectSettings from 'Utilities/selectSettings';
import getPublisher from 'Utilities/Series/getPublisher';
import translate from 'Utilities/String/translate';
import SeriesCredits from './SeriesCredits';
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
    mainTitle,
    mainOverview,
    year,
    overview: lookupOverview,
    images,
    creators,
    translations,
    folder: originalFolder,
    folderOptions: originalFolderOptions,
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

  const {
    monitor,
    qualityProfileId,
    rootFolderPath,
    searchForCutoffUnmetChapters,
    searchForMissingChapters,
    volumeFolder,
    editionFolder,
    ordering: orderingSetting,
    tags,
  } = settings;

  const translation = translations.find((t) => t.language.id === language.id);
  const title = translation?.title ?? mainTitle ?? lookupTitle;
  const overview = translation?.overview ?? mainOverview ?? lookupOverview;
  const languageFolder = folders.find((f) => f.language.id === language.id);
  const folderOptions = languageFolder?.folderOptions ?? originalFolderOptions;
  const { data: rootFolders } = useRootFolders();
  const [chosen, setChosen] = useState<{ path: string; folder: string }>();
  const templateFolder = languageFolder?.folder ?? originalFolder;
  const folder = chosen?.folder ?? templateFolder;

  useEffect(() => {
    setChosen(undefined);
  }, [folderOptions]);

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged<string | number | boolean | number[]>) => {
      setAddSeriesOption(name as keyof AddSeriesOptions, value);
    },
    []
  );

  const handleRootFolderChange = useCallback(
    ({ value }: InputChanged<string>) => {
      const getFolder = (rootPath: string) =>
        value.startsWith(rootPath)
          ? value.slice(rootPath.length).replace(/^[\\/]+/, '')
          : '';

      const root = rootFolders.find(
        (r) => value !== r.path && folderOptions.includes(getFolder(r.path))
      );

      setChosen(
        root ? { path: value, folder: getFolder(root.path) } : undefined
      );
      setAddSeriesOption('rootFolderPath', root ? root.path : value);
    },
    [folderOptions, rootFolders]
  );

  const handleOrderingChange = useCallback(
    ({ value }: InputChanged<string | number | boolean | number[]>) => {
      setOrdering(value as Order);
      setAddSeriesOption('ordering', value as Order);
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
      ...(chosen ? { path: chosen.path } : {}),
      addOptions: {
        monitor: monitor.value,
        searchForMissingChapters: searchForMissingChapters.value,
        searchForCutoffUnmetChapters: searchForCutoffUnmetChapters.value,
      },
      qualityProfileId: qualityProfileId.value,
      ordering,
      language,
      volumeFolder: volumeFolder.value,
      editionFolder: editionFolder.value,
      tags: tags.value,
    });
  }, [
    series,
    ordering,
    rootFolderPath,
    chosen,
    language,
    monitor,
    qualityProfileId,
    volumeFolder,
    editionFolder,
    searchForMissingChapters,
    searchForCutoffUnmetChapters,
    tags,
    addSeries,
  ]);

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
            <SeriesCredits
              creators={creators}
              publisher={getPublisher(series, language)}
            />

            {overview ? (
              <Markdown className={styles.intro} data={overview} />
            ) : null}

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
                    seriesFolder: templateFolder,
                    isWindows,
                  }}
                  selectedValueOptions={{
                    seriesFolder: folder,
                    isWindows,
                  }}
                  seriesFolderOptions={folderOptions}
                  onChange={handleRootFolderChange}
                  {...rootFolderPath}
                  value={chosen?.path ?? rootFolderPath.value}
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

              <SeriesFolderInputs
                volumeFolder={volumeFolder}
                editionFolder={editionFolder}
                onInputChange={handleInputChange}
              />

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
                  {translate('Ordering')}

                  <Popover
                    anchor={
                      <Icon className={styles.labelIcon} name={icons.INFO} />
                    }
                    title={translate('Ordering')}
                    body={<OrderPopoverContent />}
                    position={tooltipPositions.RIGHT}
                  />
                </FormLabel>
                <FormInputHelpText text={translate('OrderingHelpText')} />
                <FormInput
                  type={inputTypes.ORDER_SELECT}
                  name="ordering"
                  onChange={handleOrderingChange}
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
