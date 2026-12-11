import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import ClipboardButton from 'Components/Link/ClipboardButton';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import Popover from 'Components/Tooltip/Popover';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import {
  icons,
  inputTypes,
  kinds,
  sizes,
  tooltipPositions,
} from 'Helpers/Props';
import RetagPreviewModal from 'Retag/RetagPreviewModal';
import { CheckInputChanged } from 'typings/inputs';
import formatBytes from 'Utilities/Number/formatBytes';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import translate from 'Utilities/String/translate';
import ChapterFormats from 'Work/ChapterFormats';
import { MoveTarget } from 'Work/getEditionSource';
import { WorkFile } from 'WorkFile/WorkFile';
import MediaInfo from './MediaInfo';
import WorkFileEditionMenu from './WorkFileEditionMenu';
import styles from './WorkFileCard.module.css';

interface WorkFileCardProps {
  workFile: WorkFile;
  linkedSeriesTitles: string[];
  editionName?: string;
  moveTargets: MoveTarget[];
  chapterTerm?: string;
  onDeleteWorkFile(deleteLinked: boolean): void;
}

function getSeparatorIndex(path: string) {
  return Math.max(path.lastIndexOf('/'), path.lastIndexOf('\\'));
}

function getFileName(path: string) {
  return path.slice(getSeparatorIndex(path) + 1);
}

function getFolder(path: string) {
  const index = getSeparatorIndex(path);

  if (index === -1) {
    return '';
  }

  const isRoot = index === 0 || path[index - 1] === ':';

  return path.slice(0, isRoot ? index + 1 : index);
}

interface FileChipProps {
  label: string;
  className?: string;
  title?: string;
  children: React.ReactNode;
}

function FileChip({ label, className, title, children }: FileChipProps) {
  return (
    <span className={classNames(styles.chip, className)} title={title}>
      <span className={styles.chipLabel}>{label}</span>
      <span className={styles.chipValue}>{children}</span>
    </span>
  );
}

function WorkFileCard({
  workFile,
  linkedSeriesTitles,
  editionName,
  moveTargets,
  chapterTerm,
  onDeleteWorkFile,
}: WorkFileCardProps) {
  const {
    id,
    seriesId,
    path,
    size,
    languages,
    quality,
    qualityCutoffNotMet,
    customFormats,
    customFormatScore,
    releaseGroup,
    mediaInfo,
    isChapterPart,
    chapterPart,
    chapterPartTotal,
  } = workFile;

  const [
    isRemoveWorkFileModalOpen,
    setRemoveWorkFileModalOpen,
    setRemoveWorkFileModalClosed,
  ] = useModalOpenState(false);

  const [deleteLinked, setDeleteLinked] = useState(false);
  const [isRetagModalOpen, setRetagModalOpen, setRetagModalClosed] =
    useModalOpenState(false);

  const handleDeleteLinkedChange = useCallback(
    ({ value }: CheckInputChanged) => {
      setDeleteLinked(value);
    },
    []
  );

  const handleRemoveWorkFilePress = useCallback(() => {
    onDeleteWorkFile(deleteLinked);
    setRemoveWorkFileModalClosed();
  }, [deleteLinked, onDeleteWorkFile, setRemoveWorkFileModalClosed]);

  const linkedSeries = linkedSeriesTitles.join(', ');

  const folder = getFolder(path);

  const image = [
    mediaInfo?.imageFormat,
    mediaInfo?.imageWidth && mediaInfo?.imageHeight
      ? `${mediaInfo.imageWidth}×${mediaInfo.imageHeight}`
      : null,
  ]
    .filter(Boolean)
    .join(' ');

  const languageNames = languages.map(({ name }) => name).join(' · ');

  const { revision } = quality;

  const revisionText = [
    revision.real > 0 ? translate('Real') : null,
    revision.isRepack ? translate('Repack') : null,
    !revision.isRepack && revision.version > 1 ? translate('Proper') : null,
  ]
    .filter(Boolean)
    .join(' ');

  const score = formatCustomFormatScore(
    customFormatScore,
    customFormats.length
  );

  return (
    <div className={styles.card}>
      <div className={styles.header}>
        <div className={styles.fileInfo}>
          <div className={styles.fileName}>{getFileName(path)}</div>

          <div className={styles.folder}>
            <span className={styles.folderIcon}>
              <Icon name={icons.FOLDER} size={13} />
            </span>

            <span className={styles.folderPath}>{folder}</span>

            <ClipboardButton
              className={styles.copyButton}
              value={path}
              kind={kinds.DEFAULT}
            />
          </div>
        </div>

        <div className={styles.actions}>
          {mediaInfo ? (
            <Popover
              anchor={
                <span className={styles.mediaInfoAnchor}>
                  <Icon name={icons.MEDIA_INFO} size={13} />
                  {translate('MediaInfo')}
                </span>
              }
              title={translate('MediaInfo')}
              body={<MediaInfo {...mediaInfo} />}
              position={tooltipPositions.LEFT}
            />
          ) : null}

          <WorkFileEditionMenu
            className={styles.editionButton}
            workFileId={id}
            targets={moveTargets}
            chapterTerm={chapterTerm}
          />

          <Button
            className={styles.retagButton}
            kind={kinds.DEFAULT}
            size={sizes.SMALL}
            outline={true}
            title={translate('RetagFile')}
            aria-label={translate('RetagFile')}
            onPress={setRetagModalOpen}
          >
            <Icon name={icons.RETAG} size={13} />
          </Button>

          <Button
            className={styles.deleteButton}
            kind={kinds.DANGER}
            size={sizes.SMALL}
            outline={true}
            title={translate('DeleteWorkFromDisk')}
            aria-label={translate('DeleteWorkFromDisk')}
            onPress={setRemoveWorkFileModalOpen}
          >
            <Icon name={icons.DELETE} size={13} />
          </Button>
        </div>
      </div>

      <div className={styles.chips}>
        <FileChip label={translate('Size')}>{formatBytes(size)}</FileChip>

        <FileChip
          label={translate('Quality')}
          title={
            qualityCutoffNotMet ? translate('QualityCutoffNotMet') : undefined
          }
        >
          {quality.quality.name}
          {revisionText ? (
            <span className={styles.revision}> {revisionText}</span>
          ) : null}
          {qualityCutoffNotMet ? (
            <Icon
              className={styles.cutoffIcon}
              name={icons.UPGRADE}
              size={12}
            />
          ) : null}
        </FileChip>

        {mediaInfo?.pageCount ? (
          <FileChip label={translate('Pages')}>{mediaInfo.pageCount}</FileChip>
        ) : null}

        {image ? <FileChip label={translate('Image')}>{image}</FileChip> : null}

        {isChapterPart && chapterPart ? (
          <FileChip label={translate('ChapterPart')}>
            {chapterPartTotal
              ? `${chapterPart}/${chapterPartTotal}`
              : chapterPart}
          </FileChip>
        ) : null}

        {editionName ? (
          <FileChip label={translate('Edition')}>{editionName}</FileChip>
        ) : null}

        {languageNames ? (
          <FileChip label={translate('Languages')}>{languageNames}</FileChip>
        ) : null}

        {releaseGroup ? (
          <FileChip label={translate('Group')}>{releaseGroup}</FileChip>
        ) : null}
      </div>

      {customFormats.length ? (
        <div className={styles.formats}>
          <span className={styles.formatsLabel}>
            {translate('CustomFormats')}
          </span>

          <span
            className={classNames(
              styles.scoreValue,
              customFormatScore > 0 && styles.positive,
              customFormatScore < 0 && styles.negative
            )}
            title={translate('CustomFormatScore')}
          >
            {score}
          </span>

          <div className={styles.formatList}>
            <ChapterFormats formats={customFormats} />
          </div>
        </div>
      ) : null}

      <ConfirmModal
        isOpen={isRemoveWorkFileModalOpen}
        kind={kinds.DANGER}
        title={translate('DeleteWorkFile')}
        message={
          <>
            {translate('DeleteWorkFileMessage', { path })}

            {linkedSeriesTitles.length ? (
              <FormRow>
                <FormLabel>{translate('DeleteInLinkedSeries')}</FormLabel>
                <FormInputHelpText
                  text={translate('DeleteInLinkedSeriesHelpText', {
                    series: linkedSeries,
                  })}
                />
                <FormInput
                  type={inputTypes.CHECK}
                  name="deleteLinked"
                  value={deleteLinked}
                  kind={kinds.DANGER}
                  onChange={handleDeleteLinkedChange}
                />
              </FormRow>
            ) : null}
          </>
        }
        confirmLabel={translate('Delete')}
        onConfirm={handleRemoveWorkFilePress}
        onCancel={setRemoveWorkFileModalClosed}
      />

      <RetagPreviewModal
        isOpen={isRetagModalOpen}
        seriesId={seriesId}
        workFileId={id}
        onModalClose={setRetagModalClosed}
      />
    </div>
  );
}

export default WorkFileCard;
