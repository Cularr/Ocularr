import classNames from 'classnames';
import React, { useCallback, useMemo, useState } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import CheckInput from 'Components/Form/CheckInput';
import EnhancedSelectInput, {
  EnhancedSelectInputValue,
} from 'Components/Form/Select/EnhancedSelectInput';
import LanguageSelectInput from 'Components/Form/Select/LanguageSelectInput';
import MonitorWorksSelectInput from 'Components/Form/Select/MonitorWorksSelectInput';
import OrderSelectInput from 'Components/Form/Select/OrderSelectInput';
import QualityProfileSelectInput from 'Components/Form/Select/QualityProfileSelectInput';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import { kinds } from 'Helpers/Props';
import SeriesPoster from 'Series/SeriesPoster';
import { CheckInputChanged, InputChanged } from 'typings/inputs';
import formatSeriesMatch from 'Utilities/Series/formatSeriesMatch';
import getPublisher from 'Utilities/Series/getPublisher';
import translate from 'Utilities/String/translate';
import { ImportSeriesEligibility } from './importSeriesEligibility';
import ImportSeriesFileListModal from './ImportSeriesFileListModal';
import {
  ImportSeriesItem,
  UnamppedFolderItem,
  updateImportSeriesItem,
  useImportSeriesItem,
} from './importSeriesStore';
import ImportSeriesSelectSeries from './SelectSeries/ImportSeriesSelectSeries';
import styles from './ImportSeriesCard.module.css';

const HIDE_HINT = { includeHint: false };

function getMatchStatusLabel(eligibility: ImportSeriesEligibility) {
  switch (eligibility) {
    case 'existing':
      return translate('AlreadyInLibrary');
    case 'duplicate':
      return translate('DuplicateMatch');
    case 'unmatched':
      return translate('Pending');
    case 'ready':
    default:
      return null;
  }
}

interface ImportSeriesCardProps {
  unmappedFolder: UnamppedFolderItem;
  duplicateIds: string[];
  eligibility: ImportSeriesEligibility;
  isCompact: boolean;
  isStacked: boolean;
}

function ImportSeriesCard({
  unmappedFolder,
  duplicateIds,
  eligibility,
  isCompact,
  isStacked,
}: ImportSeriesCardProps) {
  const id = unmappedFolder.id;

  const item = useImportSeriesItem(unmappedFolder.id);

  const {
    name,
    relativePath,
    language,
    monitor,
    qualityProfileId,
    volumeFolder,
    ordering,
    selectedSeries,
    files,
    fileCount,
    reason,
    matchDistance,
    matchReasons,
  } = item ?? {};

  const [isFileListOpen, setIsFileListOpen] = useState(false);
  const matchText = matchReasons
    ? formatSeriesMatch(matchDistance, matchReasons)
    : reason;

  const handleFileListPress = useCallback(() => {
    setIsFileListOpen((isOpen) => !isOpen);
  }, []);

  const { setItemStates, toggleSelected, useIsSelected } =
    useSelect<ImportSeriesItem>();
  const isSelected = useIsSelected(id);
  const isBlocked = eligibility === 'unmatched' || eligibility === 'existing';
  const needsAttention =
    isBlocked || (eligibility === 'duplicate' && !isSelected);
  const matchStatusLabel = getMatchStatusLabel(eligibility);
  const publisher = selectedSeries
    ? getPublisher(selectedSeries, language)
    : undefined;

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged) => {
      updateImportSeriesItem({ id, [name]: value });
    },
    [id]
  );

  const handleSelectedChange = useCallback(
    ({ value, shiftKey }: CheckInputChanged) => {
      if (eligibility === 'duplicate') {
        setItemStates(
          value
            ? duplicateIds.map((duplicateId) => ({
                id: duplicateId,
                isSelected: duplicateId === id,
              }))
            : [{ id, isSelected: false }]
        );

        return;
      }

      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [id, duplicateIds, eligibility, setItemStates, toggleSelected]
  );

  const [isSearching, setIsSearching] = useState(false);

  const volumeFolderOptions: EnhancedSelectInputValue<boolean>[] = useMemo(
    () => [
      { key: true, value: translate('Yes') },
      { key: false, value: translate('No') },
    ],
    []
  );

  return (
    <div
      className={classNames(
        styles.rowLayout,
        isCompact && styles.compact,
        isStacked && styles.stacked,
        needsAttention && styles.needsAttention,
        selectedSeries && styles.matched,
        isSearching && styles.searching
      )}
    >
      <CheckInput
        className={styles.selectInput}
        containerClassName={styles.selectContainer}
        name={id}
        ariaLabel={translate('SelectRow')}
        value={isSelected}
        isDisabled={isBlocked}
        onChange={handleSelectedChange}
      />

      <div className={styles.poster}>
        {selectedSeries ? (
          <SeriesPoster
            title={selectedSeries.title}
            images={selectedSeries.images}
            size={250}
            lazy={false}
            overflow={true}
          />
        ) : (
          <div className={styles.posterPlaceholder}>?</div>
        )}
      </div>

      <div
        className={classNames(
          styles.seriesInfo,
          needsAttention && styles.attentionInfo
        )}
      >
        <div className={styles.identity}>
          {selectedSeries ? (
            <>
              <div className={styles.titleRow}>
                <ImportSeriesSelectSeries
                  id={id}
                  onInputChange={handleInputChange}
                  onEditingChange={setIsSearching}
                />
              </div>

              <div className={styles.source}>
                <span className={styles.folder}>{relativePath}</span>
                {publisher ? ` · ${publisher}` : null}
              </div>
            </>
          ) : (
            <>
              <div className={styles.folderName}>{name}</div>
              <div className={styles.source}>
                <span className={styles.folder}>{unmappedFolder.path}</span>
              </div>
            </>
          )}

          {fileCount ? (
            <Link className={styles.fileCount} onPress={handleFileListPress}>
              {translate('UnsortedFileCount', { count: fileCount })}
            </Link>
          ) : null}

          {matchText ? (
            <div className={styles.matchReason} title={matchText}>
              {matchText}
            </div>
          ) : null}

          <ImportSeriesFileListModal
            isOpen={isFileListOpen && !!files}
            title={name ?? ''}
            files={files ?? []}
            onModalClose={handleFileListPress}
          />
        </div>

        {needsAttention && matchStatusLabel ? (
          <>
            <Label
              className={classNames(
                styles.matchStatus,
                !selectedSeries && styles.matchStatusStackedHidden
              )}
              kind={kinds.WARNING}
            >
              {matchStatusLabel}
            </Label>

            {selectedSeries ? null : (
              <div className={styles.matchAction}>
                <ImportSeriesSelectSeries
                  id={id}
                  onInputChange={handleInputChange}
                  onEditingChange={setIsSearching}
                />
              </div>
            )}
          </>
        ) : (
          <div className={styles.settingsRow}>
            <div className={styles.setting}>
              <div className={styles.settingLabel}>{translate('Monitor')}</div>

              <MonitorWorksSelectInput
                name="monitor"
                value={monitor}
                modalTitle={translate('Monitor')}
                isDisabled={!selectedSeries}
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
                isDisabled={!selectedSeries}
                onChange={handleInputChange}
              />
            </div>

            <div className={styles.setting}>
              <div className={styles.settingLabel}>{translate('Ordering')}</div>

              <OrderSelectInput
                name="ordering"
                value={ordering}
                modalTitle={translate('Ordering')}
                isDisabled={!selectedSeries}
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
                isDisabled={!selectedSeries}
                includeAny={false}
                onChange={handleInputChange}
              />
            </div>

            <div className={styles.setting}>
              <div className={styles.settingLabel}>
                {translate('VolumeFolder')}
              </div>

              <EnhancedSelectInput
                name="volumeFolder"
                value={volumeFolder}
                modalTitle={translate('VolumeFolder')}
                values={volumeFolderOptions}
                isDisabled={!selectedSeries}
                onChange={handleInputChange}
              />
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

export default ImportSeriesCard;
