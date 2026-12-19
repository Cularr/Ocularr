import React, { useCallback, useEffect, useMemo, useState } from 'react';
import SeriesMonitorNewItemsOptionsPopoverContent from 'AddSeries/SeriesMonitorNewItemsOptionsPopoverContent';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputButton from 'Components/Form/FormInputButton';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import PendingChangesModal from 'Components/Modal/PendingChangesModal';
import Popover from 'Components/Tooltip/Popover';
import useModalCloseGuard from 'Helpers/Hooks/useModalCloseGuard';
import { usePendingChangesStore } from 'Helpers/Hooks/usePendingChangesStore';
import usePrevious from 'Helpers/Hooks/usePrevious';
import useUnsavedChanges from 'Helpers/Hooks/useUnsavedChanges';
import {
  icons,
  inputTypes,
  kinds,
  sizes,
  tooltipPositions,
} from 'Helpers/Props';
import MoveSeriesModal from 'Series/MoveSeries/MoveSeriesModal';
import Series from 'Series/Series';
import SeriesFolderInputs from 'Series/SeriesFolderInputs';
import SeriesMovePending from 'Series/SeriesMovePending';
import { useSaveSeries, useSingleSeries } from 'Series/useSeries';
import { MANUAL_EDITION_PROFILE_ID } from 'Settings/Profiles/Edition/useEditionProfiles';
import { InputChanged } from 'typings/inputs';
import selectSettings from 'Utilities/selectSettings';
import translate from 'Utilities/String/translate';
import EditSeriesAlsoMonitor from './EditSeriesAlsoMonitor';
import getEditionOptions from './getEditionOptions';
import RootFolderModal from './RootFolder/RootFolderModal';
import { RootFolderUpdated } from './RootFolder/RootFolderModalContent';
import useEditSeriesMonitored from './useEditSeriesMonitored';
import styles from './EditSeriesModalContent.module.css';

export interface EditSeriesModalContentProps {
  seriesId: number;
  onModalClose: () => void;
  onDeleteSeriesPress: () => void;
}

function EditSeriesModalContent({
  seriesId,
  onModalClose,
  onDeleteSeriesPress,
}: EditSeriesModalContentProps) {
  const series = useSingleSeries(seriesId)!;

  const {
    title,
    monitorNewItems,
    volumeFolder,
    editionFolder,
    qualityProfileId,
    editionProfileId,
    collections,
    selectedCollectionId,
    language,
    path,
    pendingPath,
    tags,
    rootFolderPath: initialRootFolderPath,
  } = series;

  const { pendingChanges, setPendingChange, hasPendingChanges } =
    usePendingChangesStore<Series>({}, series);
  const pendingCollectionId =
    pendingChanges.selectedCollectionId ?? selectedCollectionId;
  const isEditionProfileChanged =
    !!pendingChanges.editionProfileId &&
    pendingChanges.editionProfileId !== editionProfileId;
  const {
    monitored,
    isMonitoredChanged,
    saveMonitored,
    handleMonitoredChange,
    handleEditionsMonitoredChange,
    resetEditionsMonitored,
    ...editions
  } = useEditSeriesMonitored(
    series,
    pendingCollectionId,
    isEditionProfileChanged,
    onModalClose
  );
  const { onClose, pendingChangesModalProps } = useUnsavedChanges({
    hasUnsavedChanges: hasPendingChanges || isMonitoredChanged,
    onDiscard: onModalClose,
  });

  useModalCloseGuard(onClose);

  const [isRootFolderModalOpen, setIsRootFolderModalOpen] = useState(false);
  const [rootFolderPath, setRootFolderPath] = useState(initialRootFolderPath);
  const isPathChanging = !!(
    pendingChanges.path && path !== pendingChanges.path
  );
  const [isConfirmMoveModalOpen, setIsConfirmMoveModalOpen] = useState(false);

  const { saveSeries, isSaving, saveError } = useSaveSeries();
  const wasSaving = usePrevious(isSaving);

  const { settings, ...otherSettings } = useMemo(() => {
    return selectSettings(
      {
        monitorNewItems,
        volumeFolder,
        editionFolder,
        qualityProfileId,
        editionProfileId,
        selectedCollectionId,
        language,
        path,
        tags,
      },
      pendingChanges,
      saveError
    );
  }, [
    monitorNewItems,
    volumeFolder,
    editionFolder,
    qualityProfileId,
    editionProfileId,
    selectedCollectionId,
    language,
    path,
    tags,
    pendingChanges,
    saveError,
  ]);

  const collectionOptions = useMemo(() => {
    return getEditionOptions(collections, series.chapterTerm);
  }, [collections, series.chapterTerm]);

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged) => {
      // @ts-expect-error name needs to be keyof Series
      setPendingChange(name, value);
    },
    [setPendingChange]
  );

  const handleEditionProfileChange = useCallback(
    ({ name, value }: InputChanged) => {
      handleInputChange({ name, value });

      if (value !== MANUAL_EDITION_PROFILE_ID) {
        handleInputChange({
          name: 'selectedCollectionId',
          value: selectedCollectionId,
        });
        resetEditionsMonitored();
      }
    },
    [selectedCollectionId, handleInputChange, resetEditionsMonitored]
  );

  const handleRootFolderPress = useCallback(() => {
    setIsRootFolderModalOpen(true);
  }, []);

  const handleRootFolderModalClose = useCallback(() => {
    setIsRootFolderModalOpen(false);
  }, []);

  const handleRootFolderChange = useCallback(
    ({
      path: newPath,
      rootFolderPath: newRootFolderPath,
    }: RootFolderUpdated) => {
      setIsRootFolderModalOpen(false);
      setRootFolderPath(newRootFolderPath);
      handleInputChange({ name: 'path', value: newPath });
    },
    [handleInputChange]
  );

  const handleCancelPress = useCallback(() => {
    setIsConfirmMoveModalOpen(false);
  }, []);

  const handleSavePress = useCallback(() => {
    if (isPathChanging && !isConfirmMoveModalOpen) {
      setIsConfirmMoveModalOpen(true);
    } else {
      setIsConfirmMoveModalOpen(false);

      saveSeries({ ...series, ...pendingChanges }, false, saveMonitored);
    }
  }, [
    series,
    isPathChanging,
    isConfirmMoveModalOpen,
    pendingChanges,
    saveSeries,
    saveMonitored,
  ]);

  const handleMoveSeriesPress = useCallback(() => {
    setIsConfirmMoveModalOpen(false);

    saveSeries({ ...series, ...pendingChanges }, true, saveMonitored);
  }, [series, pendingChanges, saveSeries, saveMonitored]);

  useEffect(() => {
    if (!isSaving && wasSaving && !saveError && !editions.isSavingMonitored) {
      onModalClose();
    }
  }, [
    isSaving,
    wasSaving,
    saveError,
    editions.isSavingMonitored,
    onModalClose,
  ]);

  return (
    <ModalContent onModalClose={onClose}>
      <ModalHeader>{translate('EditSeriesModalHeader', { title })}</ModalHeader>

      <ModalBody>
        <Form {...otherSettings}>
          {selectedCollectionId ? (
            <FormRow size={sizes.MEDIUM}>
              <FormLabel>{translate('Monitored')}</FormLabel>

              <FormInputHelpText text={translate('MonitoredWorksHelpText')} />
              <FormInput
                type={inputTypes.CHECK}
                name="monitored"
                value={monitored}
                onChange={handleMonitoredChange}
              />
            </FormRow>
          ) : null}

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>
              {translate('MonitorNewVolumes')}
              <Popover
                anchor={<Icon className={styles.labelIcon} name={icons.INFO} />}
                title={translate('MonitorNewVolumes')}
                body={<SeriesMonitorNewItemsOptionsPopoverContent />}
                position={tooltipPositions.RIGHT}
              />
            </FormLabel>

            <FormInputHelpText text={translate('MonitorNewVolumesHelpText')} />
            <FormInput
              type={inputTypes.MONITOR_NEW_ITEMS_SELECT}
              name="monitorNewItems"
              {...settings.monitorNewItems}
              onChange={handleInputChange}
            />
          </FormRow>

          <SeriesFolderInputs
            volumeFolder={settings.volumeFolder}
            editionFolder={settings.editionFolder}
            isEdit={true}
            onInputChange={handleInputChange}
          />

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('QualityProfile')}</FormLabel>

            <FormInput
              type={inputTypes.QUALITY_PROFILE_SELECT}
              name="qualityProfileId"
              {...settings.qualityProfileId}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('EditionProfile')}</FormLabel>

            <FormInputHelpText text={translate('EditionProfileEditHelpText')} />
            <FormInput
              type={inputTypes.EDITION_PROFILE_SELECT}
              name="editionProfileId"
              {...settings.editionProfileId}
              includeManual={true}
              onChange={handleEditionProfileChange}
            />
          </FormRow>

          {settings.editionProfileId.value === MANUAL_EDITION_PROFILE_ID ? (
            <>
              <FormRow size={sizes.MEDIUM}>
                <FormLabel>{translate('Edition')}</FormLabel>

                <FormInputHelpText text={translate('EditionHelpText')} />
                <FormInput
                  type={inputTypes.SELECT}
                  name="selectedCollectionId"
                  {...settings.selectedCollectionId}
                  values={collectionOptions}
                  isDisabled={!collectionOptions.length}
                  onChange={handleInputChange}
                />
              </FormRow>

              <EditSeriesAlsoMonitor
                collections={collections}
                selectedCollectionId={pendingCollectionId}
                chapterTerm={series.chapterTerm}
                editionsMonitored={editions.editionsMonitored}
                onChange={handleEditionsMonitoredChange}
              />
            </>
          ) : null}

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('Language')}</FormLabel>

            <FormInputHelpText text={translate('SeriesLanguageHelpText')} />
            <FormInput
              type={inputTypes.LANGUAGE_SELECT}
              name="language"
              {...settings.language}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>
              {translate('Path')}

              {pendingPath ? (
                <SeriesMovePending
                  className={styles.labelIcon}
                  pendingPath={pendingPath}
                />
              ) : null}
            </FormLabel>

            <FormInput
              type={inputTypes.PATH}
              name="path"
              {...settings.path}
              buttons={[
                <FormInputButton
                  key="fileBrowser"
                  kind={kinds.DEFAULT}
                  title={translate('RootFolder')}
                  onPress={handleRootFolderPress}
                >
                  <Icon name={icons.ROOT_FOLDER} />
                </FormInputButton>,
              ]}
              includeFiles={false}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('Tags')}</FormLabel>

            <FormInput
              type={inputTypes.TAG}
              name="tags"
              {...settings.tags}
              onChange={handleInputChange}
            />
          </FormRow>
        </Form>
      </ModalBody>

      <ModalFooter>
        <Button
          className={styles.deleteButton}
          kind={kinds.DANGER}
          onPress={onDeleteSeriesPress}
        >
          {translate('Delete')}
        </Button>

        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <SpinnerErrorButton
          error={saveError ?? editions.saveMonitoredError}
          isSpinning={isSaving || editions.isSavingMonitored}
          onPress={handleSavePress}
        >
          {translate('Save')}
        </SpinnerErrorButton>
      </ModalFooter>

      <RootFolderModal
        isOpen={isRootFolderModalOpen}
        seriesId={seriesId}
        languageId={settings.language.value.id}
        rootFolderPath={rootFolderPath}
        onSavePress={handleRootFolderChange}
        onModalClose={handleRootFolderModalClose}
      />

      <MoveSeriesModal
        originalPath={path}
        destinationPath={pendingChanges.path}
        isOpen={isConfirmMoveModalOpen}
        onModalClose={handleCancelPress}
        onSavePress={handleSavePress}
        onMoveSeriesPress={handleMoveSeriesPress}
      />

      <PendingChangesModal {...pendingChangesModalProps} />
    </ModalContent>
  );
}

export default EditSeriesModalContent;
