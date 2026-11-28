import React, { useCallback, useEffect, useState } from 'react';
import Alert from 'Components/Alert';
import FieldSet from 'Components/FieldSet';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputButton from 'Components/Form/FormInputButton';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import useDebounce from 'Helpers/Hooks/useDebounce';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { inputTypes, kinds, sizes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import NamingModal, { NamingModalOptions } from './NamingModal';
import {
  NamingSettingsModel,
  useManageNamingSettings,
  useNamingExamples,
} from './useNamingSettings';
import styles from './Naming.module.css';

interface NamingProps {
  setChildSave: (saveCallback: () => void) => void;
  onChildStateChange: (state: {
    isSaving: boolean;
    hasPendingChanges: boolean;
  }) => void;
}

function Naming({ setChildSave, onChildStateChange }: NamingProps) {
  const {
    settings,
    updateSetting,
    isFetching,
    error,
    hasSettings,
    hasPendingChanges,
    isSaving,
    saveSettings,
  } = useManageNamingSettings();

  const debouncedSettings = useDebounce(settings, 300);
  const { examples } = useNamingExamples(debouncedSettings);
  const examplesPopulated = !!examples;

  const [isNamingModalOpen, setNamingModalOpen, setNamingModalClosed] =
    useModalOpenState(false);
  const [namingModalOptions, setNamingModalOptions] =
    useState<NamingModalOptions | null>(null);

  const handleInputChange = useCallback(
    (change: InputChanged) => {
      const key = change.name as keyof NamingSettingsModel;

      updateSetting(key, change.value as NamingSettingsModel[typeof key]);
    },
    [updateSetting]
  );

  const handleHierarchicalNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'hierarchicalChapterFormat',
      volume: true,
      work: true,
      additional: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleChronologicalNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'chronologicalChapterFormat',
      volume: true,
      work: true,
      chronological: true,
      additional: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleSequentialNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'sequentialChapterFormat',
      volume: true,
      work: true,
      sequential: true,
      additional: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleSeriesFolderNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'seriesFolderFormat',
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleVolumeFolderNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'volumeFolderFormat',
      volume: true,
      volumeTitle: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleSpecialsFolderNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'specialsFolderFormat',
      volume: true,
      volumeTitle: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const renameChapters = hasSettings && settings.renameChapters.value;
  const replaceIllegalCharacters =
    hasSettings && settings.replaceIllegalCharacters.value;

  const multiChapterStyleOptions: EnhancedSelectInputValue<number>[] = [
    { key: 0, value: translate('Extend'), hint: 'Vol01Ch01-02-03' },
    { key: 1, value: translate('Duplicate'), hint: 'Vol01Ch01.Vol01Ch02' },
    { key: 2, value: translate('Repeat'), hint: 'Vol01Ch01Ch02Ch03' },
    { key: 3, value: translate('Scene'), hint: 'Vol01Ch01-Ch02-Ch03' },
    { key: 4, value: translate('Range'), hint: 'Vol01Ch01-03' },
    { key: 5, value: translate('PrefixedRange'), hint: 'Vol01Ch01-Ch03' },
  ];

  const colonReplacementOptions: EnhancedSelectInputValue<number>[] = [
    { key: 0, value: translate('Delete') },
    { key: 1, value: translate('ReplaceWithDash') },
    { key: 2, value: translate('ReplaceWithSpaceDash') },
    { key: 3, value: translate('ReplaceWithSpaceDashSpace') },
    {
      key: 4,
      value: translate('SmartReplace'),
      hint: translate('SmartReplaceHint'),
    },
    {
      key: 5,
      value: translate('Custom'),
      hint: translate('CustomColonReplacementFormatHint'),
    },
  ];

  const hierarchicalChapterFormatHelpTexts = [];
  const hierarchicalChapterFormatErrors = [];
  const chronologicalChapterFormatHelpTexts = [];
  const chronologicalChapterFormatErrors = [];
  const sequentialChapterFormatHelpTexts = [];
  const sequentialChapterFormatErrors = [];
  const seriesFolderFormatHelpTexts = [];
  const seriesFolderFormatErrors = [];
  const volumeFolderFormatHelpTexts = [];
  const volumeFolderFormatErrors = [];
  const specialsFolderFormatHelpTexts = [];
  const specialsFolderFormatErrors = [];

  if (examplesPopulated) {
    if (examples.hierarchicalChapterExample) {
      hierarchicalChapterFormatHelpTexts.push(
        `${translate('SingleChapter')}: ${examples.hierarchicalChapterExample}`
      );
    } else {
      hierarchicalChapterFormatErrors.push({
        message: translate('SingleChapterInvalidFormat'),
      });
    }

    if (examples.multiChapterExample) {
      hierarchicalChapterFormatHelpTexts.push(
        `${translate('MultiChapter')}: ${examples.multiChapterExample}`
      );
    } else {
      hierarchicalChapterFormatErrors.push({
        message: translate('MultiChapterInvalidFormat'),
      });
    }

    if (examples.chronologicalChapterExample) {
      chronologicalChapterFormatHelpTexts.push(
        `${translate('Example')}: ${examples.chronologicalChapterExample}`
      );
    } else {
      chronologicalChapterFormatErrors.push({
        message: translate('InvalidFormat'),
      });
    }

    if (examples.sequentialChapterExample) {
      sequentialChapterFormatHelpTexts.push(
        `${translate('SingleChapter')}: ${examples.sequentialChapterExample}`
      );
    } else {
      sequentialChapterFormatErrors.push({
        message: translate('SingleChapterInvalidFormat'),
      });
    }

    if (examples.sequentialMultiChapterExample) {
      sequentialChapterFormatHelpTexts.push(
        `${translate('MultiChapter')}: ${
          examples.sequentialMultiChapterExample
        }`
      );
    } else {
      sequentialChapterFormatErrors.push({
        message: translate('MultiChapterInvalidFormat'),
      });
    }

    if (examples.seriesFolderExample) {
      seriesFolderFormatHelpTexts.push(
        `${translate('Example')}: ${examples.seriesFolderExample}`
      );
    } else {
      seriesFolderFormatErrors.push({ message: translate('InvalidFormat') });
    }

    if (examples.volumeFolderExample) {
      volumeFolderFormatHelpTexts.push(
        `${translate('Example')}: ${examples.volumeFolderExample}`
      );
    } else {
      volumeFolderFormatErrors.push({ message: translate('InvalidFormat') });
    }

    if (examples.specialsFolderExample) {
      specialsFolderFormatHelpTexts.push(
        `${translate('Example')}: ${examples.specialsFolderExample}`
      );
    } else {
      specialsFolderFormatErrors.push({ message: translate('InvalidFormat') });
    }
  }

  useEffect(() => {
    onChildStateChange({
      hasPendingChanges,
      isSaving,
    });
  }, [hasPendingChanges, isSaving, onChildStateChange]);

  useEffect(() => {
    setChildSave(saveSettings);
  }, [setChildSave, saveSettings]);

  return (
    <FieldSet
      legend={translate('ChapterNaming')}
      caption={translate('ChapterNamingCaption')}
    >
      {isFetching ? <LoadingIndicator /> : null}
      {!isFetching && error ? (
        <Alert kind={kinds.DANGER}>
          {translate('NamingSettingsLoadError')}
        </Alert>
      ) : null}
      {hasSettings && !isFetching && !error ? (
        <Form>
          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('RenameChapters')}</FormLabel>
            <FormInputHelpText text={translate('RenameChaptersHelpText')} />
            <FormInput
              type={inputTypes.CHECK}
              name="renameChapters"
              onChange={handleInputChange}
              {...settings.renameChapters}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('ReplaceIllegalCharacters')}</FormLabel>
            <FormInputHelpText
              text={translate('ReplaceIllegalCharactersHelpText')}
            />
            <FormInput
              type={inputTypes.CHECK}
              name="replaceIllegalCharacters"
              onChange={handleInputChange}
              {...settings.replaceIllegalCharacters}
            />
          </FormRow>

          {replaceIllegalCharacters ? (
            <FormRow size={sizes.MEDIUM}>
              <FormLabel>{translate('ColonReplacement')}</FormLabel>
              <FormInputHelpText
                text={translate('ColonReplacementFormatHelpText')}
              />
              <FormInput
                type={inputTypes.SELECT}
                name="colonReplacementFormat"
                values={colonReplacementOptions}
                onChange={handleInputChange}
                {...settings.colonReplacementFormat}
              />
            </FormRow>
          ) : null}

          {replaceIllegalCharacters &&
          settings.colonReplacementFormat.value === 5 ? (
            <FormRow size={sizes.MEDIUM}>
              <FormLabel>{translate('CustomColonReplacement')}</FormLabel>
              <FormInputHelpText
                text={translate('CustomColonReplacementFormatHelpText')}
              />
              <FormInput
                type={inputTypes.TEXT}
                name="customColonReplacementFormat"
                onChange={handleInputChange}
                {...settings.customColonReplacementFormat}
              />
            </FormRow>
          ) : null}

          {renameChapters ? (
            <>
              <FormRow size={sizes.LARGE}>
                <FormLabel>{translate('HierarchicalChapterFormat')}</FormLabel>

                {hierarchicalChapterFormatHelpTexts.map((text, index) => (
                  <FormInputHelpText key={index} text={text} />
                ))}

                <FormInput
                  inputClassName={styles.namingInput}
                  type={inputTypes.TEXT}
                  name="hierarchicalChapterFormat"
                  buttons={
                    <FormInputButton
                      onPress={handleHierarchicalNamingModalOpenClick}
                    >
                      ?
                    </FormInputButton>
                  }
                  onChange={handleInputChange}
                  {...settings.hierarchicalChapterFormat}
                  errors={[
                    ...hierarchicalChapterFormatErrors,
                    ...settings.hierarchicalChapterFormat.errors,
                  ]}
                />
              </FormRow>

              <FormRow size={sizes.LARGE}>
                <FormLabel>{translate('ChronologicalChapterFormat')}</FormLabel>

                {chronologicalChapterFormatHelpTexts.map((text, index) => (
                  <FormInputHelpText key={index} text={text} />
                ))}

                <FormInput
                  inputClassName={styles.namingInput}
                  type={inputTypes.TEXT}
                  name="chronologicalChapterFormat"
                  buttons={
                    <FormInputButton
                      onPress={handleChronologicalNamingModalOpenClick}
                    >
                      ?
                    </FormInputButton>
                  }
                  onChange={handleInputChange}
                  {...settings.chronologicalChapterFormat}
                  errors={[
                    ...chronologicalChapterFormatErrors,
                    ...settings.chronologicalChapterFormat.errors,
                  ]}
                />
              </FormRow>

              <FormRow size={sizes.LARGE}>
                <FormLabel>{translate('SequentialChapterFormat')}</FormLabel>

                {sequentialChapterFormatHelpTexts.map((text, index) => (
                  <FormInputHelpText key={index} text={text} />
                ))}

                <FormInput
                  inputClassName={styles.namingInput}
                  type={inputTypes.TEXT}
                  name="sequentialChapterFormat"
                  buttons={
                    <FormInputButton
                      onPress={handleSequentialNamingModalOpenClick}
                    >
                      ?
                    </FormInputButton>
                  }
                  onChange={handleInputChange}
                  {...settings.sequentialChapterFormat}
                  errors={[
                    ...sequentialChapterFormatErrors,
                    ...settings.sequentialChapterFormat.errors,
                  ]}
                />
              </FormRow>
            </>
          ) : null}

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('SeriesFolderFormat')}</FormLabel>

            <FormInputHelpText text={translate('SeriesFolderFormatHelpText')} />

            {seriesFolderFormatHelpTexts.map((text, index) => (
              <FormInputHelpText key={index} text={text} />
            ))}

            <FormInput
              inputClassName={styles.namingInput}
              type={inputTypes.TEXT}
              name="seriesFolderFormat"
              buttons={
                <FormInputButton
                  onPress={handleSeriesFolderNamingModalOpenClick}
                >
                  ?
                </FormInputButton>
              }
              onChange={handleInputChange}
              {...settings.seriesFolderFormat}
              errors={[
                ...seriesFolderFormatErrors,
                ...settings.seriesFolderFormat.errors,
              ]}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('VolumeFolderFormat')}</FormLabel>

            {volumeFolderFormatHelpTexts.map((text, index) => (
              <FormInputHelpText key={index} text={text} />
            ))}

            <FormInput
              inputClassName={styles.namingInput}
              type={inputTypes.TEXT}
              name="volumeFolderFormat"
              buttons={
                <FormInputButton
                  onPress={handleVolumeFolderNamingModalOpenClick}
                >
                  ?
                </FormInputButton>
              }
              onChange={handleInputChange}
              {...settings.volumeFolderFormat}
              errors={[
                ...volumeFolderFormatErrors,
                ...settings.volumeFolderFormat.errors,
              ]}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('SpecialsFolderFormat')}</FormLabel>

            {specialsFolderFormatHelpTexts.map((text, index) => (
              <FormInputHelpText key={index} text={text} />
            ))}

            <FormInput
              inputClassName={styles.namingInput}
              type={inputTypes.TEXT}
              name="specialsFolderFormat"
              buttons={
                <FormInputButton
                  onPress={handleSpecialsFolderNamingModalOpenClick}
                >
                  ?
                </FormInputButton>
              }
              onChange={handleInputChange}
              {...settings.specialsFolderFormat}
              errors={[
                ...specialsFolderFormatErrors,
                ...settings.specialsFolderFormat.errors,
              ]}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('MultiChapterStyle')}</FormLabel>

            <FormInput
              type={inputTypes.SELECT}
              name="multiChapterStyle"
              values={multiChapterStyleOptions}
              onChange={handleInputChange}
              {...settings.multiChapterStyle}
            />
          </FormRow>

          {namingModalOptions ? (
            <NamingModal
              isOpen={isNamingModalOpen}
              {...namingModalOptions}
              value={settings[namingModalOptions.name].value}
              onInputChange={handleInputChange}
              onModalClose={setNamingModalClosed}
            />
          ) : null}
        </Form>
      ) : null}
    </FieldSet>
  );
}

export default Naming;
